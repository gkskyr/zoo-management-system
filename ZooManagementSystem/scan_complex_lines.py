import csv

filename = 'eu_listings_v3.csv'
delimiter = ';'

def find_complex_lines(filename):
    print(f"Scanning {filename} for lines with semicolons inside fields...")
    try:
        with open(filename, 'r', encoding='utf-8') as f:
            reader = csv.reader(f, delimiter=delimiter)
            header = next(reader)
            
            complex_lines = []
            
            for i, row in enumerate(reader, start=2): # Start at 2 (header is 1)
                for field in row:
                    if delimiter in field:
                        complex_lines.append(i)
                        break # Found one complex field in this row, move to next row
            
            if complex_lines:
                print(f"Found {len(complex_lines)} complex lines (contain ';' inside a field):")
                # Print first 20 lines as example
                print("Line numbers:", complex_lines[:20], "..." if len(complex_lines) > 20 else "")
                
                # Check specific Leucopternis line if possible
                # We know from grep it was around line 15... let's check
            else:
                print("No complex lines found (no semicolons inside fields).")

    except Exception as e:
        print(f"Error: {e}")

if __name__ == "__main__":
    find_complex_lines(filename)
