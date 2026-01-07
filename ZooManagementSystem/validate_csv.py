import csv
import sys

filename = 'eu_listings_v3.csv'
delimiter = ';'

def validate_csv(filename):
    try:
        with open(filename, 'r', encoding='utf-8') as f:
            # Read header
            header_line = f.readline()
            if not header_line:
                print("File is empty.")
                return

            # Count columns in header
            # We use the csv reader to handle quotes correctly even in header
            from io import StringIO
            reader = csv.reader(StringIO(header_line), delimiter=delimiter)
            header = next(reader)
            expected_cols = len(header)
            
            print(f"Header has {expected_cols} columns.")
            
            # Read the rest of the file
            f.seek(0)
            # Skip header in the loop
            next(f) 
            
            line_number = 1 # Header was line 1
            error_count = 0
            
            # Using csv.reader for the file content
            # strict=True raises Error on bad CSV
            csv_reader = csv.reader(f, delimiter=delimiter, strict=True)
            
            for row in csv_reader:
                line_number += 1
                if len(row) != expected_cols:
                    print(f"Row mismatch at Line {line_number}: Expected {expected_cols}, Found {len(row)}")
                    # print(f"Content: {row}")
                    error_count += 1
            
            if error_count == 0:
                print("No structural errors found. All rows have the correct column count.")
            else:
                print(f"Found {error_count} rows with errors.")

    except csv.Error as e:
        print(f"CSV Parsing Error at line {csv_reader.line_num}: {e}")
    except Exception as e:
        print(f"General Error: {e}")

if __name__ == "__main__":
    validate_csv(filename)
