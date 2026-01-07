import pandas as pd
import sys

# Define the mapping provided by the user
family_map = {
    # 🦌 Antiloplar & benzerleri
    "Bovidae": "Antilop",
    "Antilocapridae": "Antilop",

    # 🦌 Geyikler
    "Cervidae": "Geyik",
    "Moschidae": "Misk geyiği",

    # 🦒 Uzun boyunlular
    "Giraffidae": "Zürafa",
    "Okapiidae": "Okapi",

    # 🐘 Büyük otçullar
    "Elephantidae": "Fil",
    "Rhinocerotidae": "Gergedan",
    "Hippopotamidae": "Su aygırı",

    # 🐪 Çöl & yarı çöl
    "Camelidae": "Deve",

    # 🐗 Domuzlar
    "Suidae": "Yaban domuzu",
    "Tayassuidae": "Pekari",

    # 🐴 Atgiller
    "Equidae": "At",
    "Tapiridae": "Tapir",

    # 🐰 Tavşanlar
    "Leporidae": "Tavşan",
    "Ochotonidae": "Pika",

    # 🐿️ Kemirgenler
    "Muridae": "Fare",
    "Cricetidae": "Hamster",
    "Sciuridae": "Sincap",
    "Castoridae": "Kunduz",
    "Hystricidae": "Oklu kirpi",
    "Caviidae": "Kobay",
    "Chinchillidae": "Çinçilla",

    # 🐻 Ayılar
    "Ursidae": "Ayı",

    # 🦊 Etçiller (Carnivora)
    "Felidae": "Kedi",
    "Canidae": "Köpek",
    "Hyaenidae": "Sırtlan",
    "Herpestidae": "Firavun faresi",
    "Mustelidae": "Sansar",
    "Mephitidae": "Kokarca",
    "Viverridae": "Misk kedisi",
    "Ailuridae": "Kızıl panda",
    "Eupleridae": "Malgazi (Madagaskar etçili)",
    "Procyonidae": "Rakun",
    "Otariidae": "Deniz aslanı",
    "Phocidae": "Fok",
    "Odobenidae": "Mors",

    # 🦭 Deniz memelileri
    "Delphinidae": "Yunus",
    "Phocoenidae": "Yunus balığı",
    "Balaenidae": "Balina",
    "Balaenopteridae": "Balina",
    "Physeteridae": "Balina",
    "Monodontidae": "Beyaz Balina",
    "Ziphiidae": "Gagalı Balina",
    "Platanistidae": "Nehir Yunusu",
    "Iniidae": "Nehir Yunusu",
    "Sirenia": "Deniz ineği",
    "Trichechidae": "Manati",
    "Dugongidae": "Dugong",

    # 🐒 Primatlar
    "Hominidae": "İnsan maymunu",
    "Hylobatidae": "Gibon",
    "Cercopithecidae": "Maymun",
    "Atelidae": "Maymun",
    "Cebidae": "Maymun",
    "Callitrichidae": "Marmoset",
    "Lemuridae": "Lemur",
    "Indriidae": "Lemur",
    "Lorisidae": "Loris",
    "Galagidae": "Galago",
    "Daubentoniidae": "Ay-ay",

    # 🦘 Keseliler
    "Macropodidae": "Kanguru",
    "Phalangeridae": "Kuskus",
    "Vombatidae": "Vombat",
    "Dasyuridae": "Keseli sansar",
    "Didelphidae": "Opossum",
    "Petauridae": "Uçar kuskus",
    "Peramelidae": "Bandikut",

    # 🦇 Yarasalar
    "Pteropodidae": "Meyve yarasası",
    "Vespertilionidae": "Yarasa",
    "Molossidae": "Yarasa",
    "Phyllostomidae": "Yarasa",
    "Emballonuridae": "Yarasa",

    # 🦔 Diğer memeliler
    "Erinaceidae": "Kirpi",
    "Talpidae": "Köstebek",
    "Soricidae": "Fındık faresi",
    "Tubulidentata": "Karıncayiyen",
    "Bradypodidae": "Tembel hayvan",
    "Myrmecophagidae": "Karıncayiyen",
    "Dasypodidae": "Zırhlı armadillo",
    "Manidae": "Pangolin",

    # 🦜 Kuşlar (Birds) - Yeni Eklenenler
    "Psittacidae": "Asıl Papağanlar",
    "Cacatuidae": "Kakadu",
    "Loriidae": "Lori",
    "Trochilidae": "Sinek Kuşu",
    "Accipitridae": "Kartal, Şahin ve Atmaca",
    "Falconidae": "Doğan",
    "Strigidae": "Baykuş",
    "Tytonidae": "Peçeli Baykuş",
    "Phasianidae": "Sülün/Tavus kuşu",
    "Gruidae": "Turna",
    "Otididae": "Toy kuşu",
    "Columbidae": "Güvercin",
    "Bucerotidae": "Boynuzgaga",
    "Ramphastidae": "Tukan",
    "Musophagidae": "Muzcul",
    "Paradisaeidae": "Cennet Kuşu",
    "Cotingidae": "Kotinga",
    "Pittidae": "Pitta",
    "Pycnonotidae": "Bülbül",
    "Sturnidae": "Sığırcık",
    "Threskiornithidae": "Aynak/Kaşıkçı",
    "Phoenicopteridae": "Flamingo",
    "Spheniscidae": "Penguen",
    "Pelecanidae": "Pelikan",
    "Ciconiidae": "Leylek",
    "Anatidae": "Ördek/Kaz",
    "Ardeidae": "Balıkçıl",
    "Rallidae": "Yelve",
    "Laridae": "Martı",

    # Kuş Takımları (Orders)
    "Psittaciformes": "Papağan",
    "Falconiformes": "Yırtıcı Kuş",
    "Strigiformes": "Baykuş",
    "Apodiformes": "Sinek kuşu",
    "Ciconiiformes": "Leyleksiler",
    "Anseriformes": "Kazsılar",
    "Galliformes": "Kümes Kuşu",
    "Gruiformes": "Turnamsılar",
    "Charadriiformes": "Yağmur kuşları",
    "Columbiformes": "Güvercinler",
    "Passeriformes": "Ötücü Kuş",
    "Piciformes": "Ağaçkakan",
    "Coraciiformes": "Gökkuzgunlar",
    "Cuculiformes": "Guguklar",

    # 🦎 Sürüngenler (Reptiles)
    "Chamaeleonidae": "Bukalemun",
    "Gekkonidae": "Geko",
    "Varanidae": "Varan (Dev Kertenkele)",
    "Iguanidae": "İguana",
    "Agamidae": "Agama",
    "Scincidae": "Skink",
    "Teiidae": "Kamçı kuyruklu kertenkele",
    "Lacertidae": "Kertenkele",
    "Cordylidae": "Dikenli kertenkele",
    "Boidae": "Boa yılanı",
    "Pythonidae": "Piton",
    "Viperidae": "Engerek",
    "Elapidae": "Kobra/Mercan yılanı",
    "Colubridae": "Su yılanı/Kırbaç yılanı",
    "Testudinidae": "Kara kaplumbağası",
    "Geoemydidae": "Tatlı su kaplumbağası",
    "Emydidae": "Su kaplumbağası",
    "Trionychidae": "Yumuşak kabuklu kaplumbağa",
    "Cheloniidae": "Deniz kaplumbağası",
    "Dermochelyidae": "Deri sırtlı deniz kaplumbağası",
    "Crocodylidae": "Timsah",
    "Alligatoridae": "Alligator/Kayman",
    "Gavialidae": "Gavyal",

    # Sürüngen Takımları (Orders)
    "Sauria": "Kertenkele",
    "Serpentes": "Yılan",
    "Testudines": "Kaplumbağa",
    "Crocodylia": "Timsah",
    "Squamata": "Pullu sürüngenler",

    # 🐸 Amfibiler (Amphibians)
    "Bufonidae": "Kara Kurbağası",
    "Dendrobatidae": "Zehirli Ok Kurbağası",
    "Hylidae": "Ağaç Kurbağası",
    "Ranidae": "Gerçek su kurbağası",
    "Salamandridae": "Semender",
    "Ambystomatidae": "Köstebek semenderi",
    "Plethodontidae": "Akciğersiz semender",
    "Cryptobranchidae": "Dev semender",
    "Mantellidae": "Mantella kurbağası",
    "Microhylidae": "Dar ağızlı kurbağa",
    "Centrolenidae": "Cam Kurbağa (Glass Frog)",

    # Amfibi Takımları (Orders)
    "Anura": "Kurbağa",
    "Caudata": "Semender",
    "Gymnophiona": "Ayaksızlar",

    # 🐠 Balıklar (Fishes)
    "Syngnathidae": "Denizatı",
    "Acipenseridae": "Mersin balığı",
    "Anguillidae": "Yılan balığı",
    "Cyprinidae": "Sazangiller",
    "Osteoglossidae": "Arowana",
    "Poeciliidae": "Lepistes/Moli",
    "Cichlidae": "Çiklit",
    "Potamotrygonidae": "Nehir vatozu",

    # 🕷️ Omurgasızlar (Invertebrates) & Marine
    "Theraphosidae": "Tarantula",
    "Scorpionidae": "Akrep",
    "Acroporidae": "Akropora Mercanı (Geyik Boynuzu)",
    "Faviidae": "Beyin Mercan",
    "Pocillopuridae": "Karnabahar Mercanı",
    "Pocilloporidae": "Karnabahar Mercanı",
    "Poritidae": "Parmak Mercan",
    "Dendrophylliidae": "Güneş Mercan",
    "Caryophylliidae": "Mercan (Caryophylliid)",
    "Tubiporidae": "Org Borusu Mercan",
    "Milleporidae": "Ateş Mercanı",
    "Stylasteridae": "Dantel Mercanı",
    "Antipathidae": "Siyah Mercan",
    "Tridacnidae": "Dev İstiridye",
    "Nautilidae": "Nautilus",
    "Papilionidae": "Kırlangıçkuyruk Kelebek",
    "Fungiidae": "Mantar Mercanı",
    "Cepolidae": "Renkli Kara Salyangozu",
    "Unionidae": "Tatlı Su İnci Midyesi",

    # Omurgasız Takımları (Orders)
    "Scleractinia": "Taş Mercan (Sert Mercan)",
    "Antipatharia": "Siyah Mercan",
    "Gorgonacea": "Gorgon Mercan",
    "Alcyonacea": "Yumuşak Mercan",
    "Stylasterina": "Dantel Mercan",
    "Milleporina": "Ateş Mercanı",
    "Araneae": "Örümcek",
    "Scorpiones": "Akrep",
    "Lepidoptera": "Kelebek/Güve",
    "Coleoptera": "Böcek",
    "Helioporacea": "Mavi Mercan",
    "Stolonifera": "Organ Borusu Mercanı",
    "Gastropoda": "Salyangoz / Karındanbacaklı",
    
    # 🆕 Kullanıcıdan gelen yeni eklemeler (User provided additions)
    "Pitheciidae": "Maymun",
    "Carcharhinidae": "Köpekbalığı",
    "Achatinellidae": "Salyangoz",
    "Rhinobatidae": "Vatoz",
    "Cheirogaleidae": "Lemur",
    "Tupaiidae": "Ağaç sivrifaresi",
    "Tarsiidae": "Tarsiyer",
    "Myliobatidae": "Vatoz",
    "Rhinidae": "Vatoz",
    "Sphyrnidae": "Köpekbalığı",
    "Glaucostegidae": "Vatoz",
    "Aotidae": "Maymun",
    "Lepilemuridae": "Lemur",
    "Pristidae": "Testere balığı",
    "Stichopodidae": "Deniz hıyarı",
    "Potoroidae": "Fare",
    "Lamnidae": "Köpekbalığı",
    "Tachyglossidae": "Ekidne",
    "Rheidae": "Deve kuşu",
    "Alopiidae": "Köpekbalığı",
    "Holothuriidae": "Deniz hıyarı",
    "Erethizontidae": "Kirpi",
    "Polyodontidae": "Kaşıkburun balığı",
    "Pomacanthidae": "Balık",
    "Latimeriidae": "Balık",
    "Hirudinidae": "Sülük",

    # 🆕 Son Kullanıcı Eklemeleri (Final User Assignments)
    "Eschrichtiidae": "Balina",
    "Neobalaenidae": "Balina",
    "Thylacomyidae": "Bilbi",
    "Cuniculidae": "Paka",
    "Dasyproctidae": "Aguti",
    "Ptilocercidae": "Ağaç sivrifaresi",
    "Fregatidae": "Fırkateyn kuşu",
    "Sulidae": "Sümsük kuşu",
    "Podicipedidae": "Bataklık dalgıcı",
    "Diomedeidae": "Albatros",
    "Struthionidae": "Devekuşu",
    "Tinamidae": "Tinamou",
    "Trogonidae": "Trogon kuşu",
    "Sphenodontidae": "Tuatara",
    "Cetorhinidae": "Köpekbalığı",
    "Rhincodontidae": "Köpekbalığı",
    "Catostomidae": "Balık",
    "Arapaimidae": "Balık",
    "Apogonidae": "Balık",
    "Labridae": "Balık",
    "Sciaenidae": "Balık",
    "Loricariidae": "Balık",
    "Pangasiidae": "Balık",
    "Neoceratodontidae": "Akciğerli balık",
    "Mytilidae": "Midye",
    "Haliotidae": "Deniz kulağı",
    "Strombidae": "Deniz salyangozu",
    "Camaenidae": "Kara salyangozu"
}

def enrich():
    input_file = 'eu_listings_enriched.csv'
    output_file = 'eu_listings_v3.csv'

    print(f"Reading {input_file}...")
    try:
        df = pd.read_csv(input_file, sep=';', on_bad_lines='skip')
    except Exception as e:
        print(f"Error reading file: {e}")
        return

    # Normalize columns
    df.columns = [c.strip().replace('"', '') for c in df.columns]

    # Ensure CommonName2 exists
    if 'CommonName2' not in df.columns:
        df['CommonName2'] = ""

    # Helper function to find common name 2
    def get_common_name_2(row):
        # Case insensitive mapping check
        family = str(row.get('Family', '')).strip().replace('"', '')
        order = str(row.get('Order', '')).strip().replace('"', '')
        genus = str(row.get('Genus', '')).strip().replace('"', '')
        species = str(row.get('Species', '')).strip().replace('"', '')
        scientific_name = str(row.get('Scientific Name', '')).strip().replace('"', '')

        # 🦁 Big Cats Overrides
        if genus == "Panthera":
            if species == "leo": return "Aslan"
            if species == "tigris": return "Kaplan"
            if species == "pardus": return "Leopar"
            if species == "onca": return "Jaguar"
        
        if genus == "Acinonyx" and species == "jubatus": return "Çita"
        if genus == "Puma" and species == "concolor": return "Puma"

        # 🦛 Special Overrides
        # if genus == "Hexaprotodon" and species == "liberiensis": return "Hipopotam" (User reverted this)
        
        # Check Family
        if family in family_map:
            return family_map[family]
        
        # Check Order
        if order in family_map:
            return family_map[order]
            
        # If not found, return existing or empty (as requested: "bulamazsan boş bırak")
        # We preserve existing if it was already filled by something else, or if we want to overwrite?
        # User said "islem sonrasi commonname2 sutunu bos olan satirlari bana soyle ben manuel giricem",
        # implying we should fill what we can.
        # But for this specific pass, if we don't find a match, we should probably keep what is there 
        # (in case it was manually entered later) OR if the goal is to fully re-compute:
        
        # However, checking the previous logic: "If not found... return row.get('CommonName2')"
        # This keeps previous values.
        
        return row.get('CommonName2', "")

    print("Applying mapping rules...")
    df['CommonName2'] = df.apply(get_common_name_2, axis=1)

    print(f"Saving to {output_file}...")
    df.to_csv(output_file, sep=';', index=False)

    # Convert to numeric if possible (usually not needed for names) but irrelevant here
    
    # Identify empty CommonName2 rows
    # Filter where CommonName2 is null or empty string
    empty_mask = df['CommonName2'].isna() | (df['CommonName2'].astype(str).str.strip() == "")
    empty_rows = df[empty_mask]
    
    count = len(empty_rows)
    print(f"Done! Found {count} rows where CommonName2 is still empty.")
    
    if count > 0:
        print("Here are the unique families/orders for the empty rows to help you fill them manually:")
        print("Unique Families:", empty_rows['Family'].unique())
        print("Unique Orders:", empty_rows['Order'].unique())
        
        # Optionally export them to a file for review
        empty_rows.to_csv('missing_commonname2.csv', sep=';', index=False)
        print("Saved missing rows to 'missing_commonname2.csv' for review.")

if __name__ == "__main__":
    enrich()
