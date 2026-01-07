import pandas as pd
import requests
import time
import sys
import concurrent.futures

# API Cache (Global for simple script, populating from threads)
# In a rigorous app, use a Lock. For a script updates are atomic enough or we rely on main thread update.
# Actually, we collect results in main thread loop, so cache update is safe there.
api_cache = {}

manual_map = {
    # "Scientific Name": "Common Name"
}

def fetch_common_name(sci_name):
    if not sci_name: return None, None
    
    # Check manual map
    if sci_name in manual_map:
        return sci_name, manual_map[sci_name]

    try:
        # Import here to be absolutely sure
        import requests 

        # 1. Match Species
        match_url = "http://api.gbif.org/v1/species/match"
        params = {'name': sci_name, 'kingdom': 'Animalia'}
        
        response = requests.get(match_url, params=params, timeout=10)
        if response.status_code != 200:
            return sci_name, None
            
        data = response.json()
        usage_key = data.get('usageKey')
        
        if usage_key:
            # 2. Get Vernacular Names
            vernacular_url = f"http://api.gbif.org/v1/species/{usage_key}/vernacularNames"
            v_response = requests.get(vernacular_url, timeout=10)
            
            if v_response.status_code == 200:
                v_data = v_response.json()
                results = v_data.get('results', [])
                eng_names = [r['vernacularName'] for r in results if r.get('language') == 'eng']
                if eng_names:
                    return sci_name, eng_names[0]
        
        return sci_name, None
        
    except Exception as e:
        # printStack trace if needed
        return sci_name, None

def enrich_csv():
    input_file = 'eu_listings_enriched.csv'
    output_file = 'eu_listings_updated.csv'
    
    print(f"Reading {input_file}...")
    try:
        df = pd.read_csv(input_file, sep=';', on_bad_lines='skip')
    except Exception as e:
        print(f"Error reading file: {e}")
        return

    # Normalize columns
    df.columns = [c.strip().replace('"', '') for c in df.columns]
    
    sci_col_name = 'ScientificName'
    if 'ScientificName' not in df.columns:
        if 'Scientific Name' in df.columns:
            sci_col_name = 'Scientific Name'
        else:
            print(f"Error: Could not find Scientific Name column. Available columns: {df.columns.tolist()}")
            return

    if 'CommonName' not in df.columns:
        if 'Common Name' in df.columns:
            df.rename(columns={'Common Name': 'CommonName'}, inplace=True)
        else:
            df['CommonName'] = ""

    mask = df['CommonName'].isna() | (df['CommonName'].astype(str).str.strip() == "")
    missing_common_names = df[mask]
    
    total_missing = len(missing_common_names)
    print(f"Found {total_missing} rows missing Common Name.")
    
    if total_missing == 0:
        print("No missing common names found. Exiting.")
        return

    unique_sci_names = missing_common_names[sci_col_name].dropna().unique()
    print(f"Unique scientific names to fetch: {len(unique_sci_names)}")

    print("Starting API enrichment from GBIF (Parallel)...")
    
    count = 0
    start_time = time.time()

    # Use ThreadPoolExecutor
    max_workers = 20
    with concurrent.futures.ThreadPoolExecutor(max_workers=max_workers) as executor:
        future_to_sci = {executor.submit(fetch_common_name, sci): sci for sci in unique_sci_names}
        
        for future in concurrent.futures.as_completed(future_to_sci):
            sci_name = future_to_sci[future]
            try:
                s_name, c_name = future.result()
                if s_name and c_name:
                    api_cache[s_name] = c_name
            except Exception as exc:
                print(f'{sci_name} generated an exception: {exc}')
            
            count += 1
            if count % 100 == 0:
                elapsed = time.time() - start_time
                if elapsed > 0:
                    rate = count / elapsed
                    print(f"Processed {count}/{len(unique_sci_names)} species ({rate:.2f} species/sec)")

    print("API fetching complete. Applying changes to dataframe...")

    def get_common_name(row):
        current = row['CommonName']
        if pd.notna(current) and str(current).strip() != "":
            return current
        
        sci = row[sci_col_name]
        if sci in api_cache:
            return api_cache[sci]
        return current

    df['CommonName'] = df.apply(get_common_name, axis=1)

    print(f"Saving to {output_file}...")
    df.to_csv(output_file, sep=';', index=False)
    print("Done!")

if __name__ == "__main__":
    enrich_csv()
