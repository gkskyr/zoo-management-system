import csv
import collections
import sys

file_path = r'c:\Users\Göksu\OneDrive\Desktop\netepe\ZooManagementSystem\unmapped_species.csv'

families = []
try:
    with open(file_path, 'r', encoding='utf-8') as f:
        reader = csv.DictReader(f, delimiter=';')
        for row in reader:
            if 'Family' in row:
                fam = row['Family'].strip()
                if fam:
                    families.append(fam)

    counts = collections.Counter(families)
    sorted_counts = counts.most_common()
    
    print(f"Total entries processed: {len(families)}")
    print(f"Unique families found: {len(sorted_counts)}")
    print("-" * 30)
    for family, count in sorted_counts:
        print(f"{family}: {count}")

except Exception as e:
    print(f"Error: {e}")
    sys.exit(1)
