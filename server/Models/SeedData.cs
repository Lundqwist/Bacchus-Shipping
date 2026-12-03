using Microsoft.EntityFrameworkCore;

namespace BacchusShipping.Models
{
    /// <summary>
    /// Categories, drinks, campaigns and delivery zones created by the migrations, in English and Swedish.
    /// Product names are brand names, so they are the same in both languages.
    /// </summary>
    /// <remarks>
    /// "Seed data" is the starting data a new database is filled with. EF Core puts these rows into the
    /// migrations (see <see cref="Apply"/>), so running the migrations creates the tables AND fills them.
    /// The ids are fixed numbers so that EF Core can tell later which rows were added, changed or removed.
    /// </remarks>
    public static class SeedData
    {
        // The five kinds of drink. The ids are used by the products below (CategoryId).
        public static readonly Category[] Categories =
        {
            new Category { Id = 1, Name = "Beer", NameSv = "Öl" },
            new Category { Id = 2, Name = "Wine", NameSv = "Vin" },
            new Category { Id = 3, Name = "Cider", NameSv = "Cider" },
            new Category { Id = 4, Name = "Spirits", NameSv = "Sprit" },
            new Category { Id = 5, Name = "Non-alcoholic", NameSv = "Alkoholfritt" },
        };

        // A short helper that builds one Product, so the long list below stays readable.
        // "slug" is the image file name without ".svg". The "m" after numbers below (29m) means "decimal".
        private static Product P(int id, int category, string name, string slug, string description, string descriptionSv,
            decimal price, decimal abv, int ml, int stock) => new Product
        {
            Id = id,
            CategoryId = category,
            Name = name,
            Description = description,
            DescriptionSv = descriptionSv,
            Price = price,
            ImageUrl = $"/images/products/{slug}.svg",
            AlcoholPercent = abv,
            VolumeMl = ml,
            Stock = stock,
            // Hidden since the real drinks were imported (old orders still point at these); staff can show them again.
            IsActive = false,
        };

        // The made-up drinks of the first version. Image files are drawn by design/make-assets.py; keep the slugs in step with it.
        // Ids start with the category number: 1xxx beer, 2xxx wine, 3xxx cider, 4xxx spirits, 5xxx alcohol-free.
        // The arguments are: id, category, name, image slug, English text, Swedish text, price (SEK), alcohol %, ml, stock.
        public static readonly Product[] Products =
        {
            P(1001, 1, "Lantern Lane Pale Ale", "lantern-lane-pale-ale",
                "A bright, hoppy pale ale with notes of citrus and biscuit malt. Brewed for long evenings by the fire.",
                "En klar och humlig pale ale med toner av citrus och kexig malt. Bryggd för långa kvällar vid brasan.",
                29m, 5.2m, 330, 120),
            P(1002, 1, "Cobblestone Porter", "cobblestone-porter",
                "Dark and smooth, with roasted coffee, cocoa and a hint of smoke.",
                "Mörk och mjuk, med rostat kaffe, kakao och en aning rök.",
                39m, 6.0m, 330, 80),
            P(1003, 1, "Snowfall Christmas Ale", "snowfall-christmas-ale",
                "A warming seasonal ale spiced with cinnamon, orange peel and a touch of honey.",
                "En värmande säsongsöl kryddad med kanel, apelsinskal och en touch av honung.",
                45m, 7.5m, 500, 60),
            P(1004, 1, "Harbour Lager", "harbour-lager",
                "Crisp, clean and refreshing. The everyday lager for any gathering.",
                "Frisk, ren och läskande. Vardagslagern för alla tillfällen.",
                22m, 4.7m, 330, 200),
            P(1005, 1, "Old Mill Wheat Beer", "old-mill-wheat-beer",
                "Cloudy and soft, with banana and clove from the traditional yeast.",
                "Grumlig och mjuk, med banan och nejlika från den traditionella jästen.",
                35m, 5.0m, 500, 90),
            P(1006, 1, "Foggy Quay IPA", "foggy-quay-ipa",
                "A hazy IPA bursting with tropical fruit and a gentle bitterness.",
                "En disig IPA full av tropisk frukt och en mild beska.",
                42m, 6.5m, 440, 70),

            P(2001, 2, "Château Bellerive Bordeaux", "chateau-bellerive-bordeaux",
                "A classic red blend of Merlot and Cabernet with blackcurrant, cedar and soft tannins. Goes well with roast beef and hard cheese.",
                "En klassisk röd blend av Merlot och Cabernet med svarta vinbär, ceder och mjuka tanniner. Passar till rostbiff och hårdost.",
                159m, 13.5m, 750, 40),
            P(2002, 2, "Riverside Riesling", "riverside-riesling",
                "Off-dry white with green apple, lime and a long mineral finish. Goes well with spicy food and fish.",
                "Halvtorrt vitt vin med grönt äpple, lime och en lång mineralisk eftersmak. Passar till kryddstark mat och fisk.",
                119m, 11.5m, 750, 45),
            P(2003, 2, "Montebello Prosecco", "montebello-prosecco",
                "Light, fresh bubbles with pear and white flowers. Made for toasts.",
                "Lätta, friska bubblor med päron och vita blommor. Gjord för att skåla i.",
                129m, 11.0m, 750, 50),
            P(2004, 2, "Casa del Sol Rioja Reserva", "casa-del-sol-rioja-reserva",
                "Oak-aged Tempranillo with ripe cherry, vanilla and leather. Goes well with lamb.",
                "Ekfatslagrad Tempranillo med mogna körsbär, vanilj och läder. Passar till lamm.",
                179m, 14.0m, 750, 30),
            P(2005, 2, "Provence Rosé", "provence-rose",
                "Pale and dry, with strawberry and a hint of herbs. Goes well with salads and seafood.",
                "Ljus och torr, med jordgubbe och en antydan av örter. Passar till sallader och skaldjur.",
                139m, 12.5m, 750, 35),
            P(2006, 2, "Winter Glögg", "winter-glogg",
                "Scandinavian mulled red wine with cardamom, cloves and cinnamon. Serve warm with almonds and raisins.",
                "Rött vinglögg med kardemumma, nejlika och kanel. Serveras varm med mandel och russin.",
                99m, 10.0m, 750, 60),

            P(3001, 3, "Orchard Gate Dry Cider", "orchard-gate-dry-cider",
                "Pressed from crisp late-harvest apples. Dry, tangy and refreshing.",
                "Pressad av krispiga, senskördade äpplen. Torr, syrlig och läskande.",
                34m, 5.5m, 500, 80),
            P(3002, 3, "Pear and Elderflower Cider", "pear-elderflower-cider",
                "Juicy pear lifted by floral elderflower. Best served ice cold.",
                "Saftigt päron lyft av blommig fläder. Godast iskall.",
                29m, 4.5m, 330, 70),
            P(3003, 3, "Bramble Berry Cider", "bramble-berry-cider",
                "Apple cider with blackberry and raspberry. Sweet, fruity and pink.",
                "Äppelcider med björnbär och hallon. Söt, fruktig och rosa.",
                27m, 4.0m, 330, 0),

            P(4001, 4, "Highland Ember 12 Year Single Malt", "highland-ember-12",
                "Twelve years in oak casks give honey, dried fruit and a whisper of peat smoke.",
                "Tolv år på ekfat ger honung, torkad frukt och en viskning av torvrök.",
                649m, 40.0m, 700, 15),
            P(4002, 4, "Copper Still London Dry Gin", "copper-still-gin",
                "Juniper-forward with lemon peel and coriander. Perfect with tonic.",
                "Tydlig enbärston med citronskal och koriander. Perfekt med tonic.",
                399m, 41.5m, 700, 25),
            P(4003, 4, "Nordic Frost Vodka", "nordic-frost-vodka",
                "Distilled five times from winter wheat for a clean, silky finish.",
                "Destillerad fem gånger av vintervete för en ren och silkeslen avslutning.",
                349m, 40.0m, 700, 30),
            P(4004, 4, "Captain's Reserve Dark Rum", "captains-reserve-rum",
                "Rich molasses, toffee and spice from Caribbean barrels.",
                "Fyllig melass, kola och kryddor från karibiska fat.",
                379m, 40.0m, 700, 20),
            P(4005, 4, "Grandmother's Christmas Aquavit", "christmas-aquavit",
                "Caraway and dill with a festive touch of orange. A must on the Christmas table.",
                "Kummin och dill med en festlig touch av apelsin. Ett måste på julbordet.",
                299m, 40.0m, 500, 25),
            P(4006, 4, "Old Bacchus VSOP Cognac", "old-bacchus-vsop",
                "Smooth and mellow, with apricot, vanilla and toasted oak.",
                "Len och mjuk, med aprikos, vanilj och rostad ek.",
                699m, 40.0m, 700, 10),

            P(5001, 5, "Lantern Lane Alcohol-Free Pale", "lantern-lane-alcohol-free",
                "All the hoppy flavour of our pale ale, without the alcohol.",
                "All den humliga smaken från vår pale ale, utan alkohol.",
                19m, 0.5m, 330, 100),
            P(5002, 5, "Winter Spice Soda", "winter-spice-soda",
                "A dark, malty Christmas soda with hops and spices.",
                "En mörk och maltig julmust med humle och kryddor.",
                15m, 0.0m, 330, 150),
            P(5003, 5, "Premium Tonic Water", "premium-tonic-water",
                "Crisp quinine tonic, made for gin.",
                "Frisk tonic med kinin, gjord för gin.",
                12m, 0.0m, 200, 150),
            P(5004, 5, "Fiery Ginger Beer", "fiery-ginger-beer",
                "Spicy ginger with lime. A mixer for rum or a drink on its own.",
                "Het ingefära med lime. Blanda med rom eller drick den som den är.",
                15m, 0.0m, 275, 120),
            P(5005, 5, "Alcohol-Free Sparkling White", "alcohol-free-sparkling",
                "Dealcoholised sparkling wine with green apple and citrus.",
                "Avalkoholiserat mousserande vin med grönt äpple och citrus.",
                79m, 0.0m, 750, 40),
        };

        // Example offers. The dates decide when each one is active.
        public static readonly Campaign[] Campaigns =
        {
            new Campaign { Id = 1, Name = "Autumn Harvest", NameSv = "Höstskörd",
                Description = "5% off everything during the harvest month.", DescriptionSv = "5 % rabatt på allt under skördemånaden.",
                Discount = 5m, StartDate = new DateTime(2026, 10, 1), EndDate = new DateTime(2026, 10, 31, 23, 59, 59) },
            new Campaign { Id = 2, Name = "Christmas Cheer", NameSv = "Julglädje",
                Description = "10% off your whole order, all the way to Christmas Eve.", DescriptionSv = "10 % rabatt på hela beställningen, ända fram till julafton.",
                Discount = 10m, StartDate = new DateTime(2026, 12, 1), EndDate = new DateTime(2026, 12, 24, 23, 59, 59) },
            new Campaign { Id = 3, Name = "New Year Bubbles", NameSv = "Nyårsbubbel",
                Description = "15% off to ring in the new year.", DescriptionSv = "15 % rabatt när vi ringer in det nya året.",
                Discount = 15m, StartDate = new DateTime(2026, 12, 27), EndDate = new DateTime(2027, 1, 1, 23, 59, 59) },
        };

        // The areas the shop delivers to. A customer's postal code is matched against PostalCodePrefix
        // (for example "114 35" starts with "11", so it is in the inner city zone).
        public static readonly DeliveryZone[] DeliveryZones =
        {
            new DeliveryZone { Id = 1, Name = "Stockholm inner city", NameSv = "Stockholms innerstad", PostalCodePrefix = "11", DeliveryFee = 49m, MinOrderAmount = 250m },
            new DeliveryZone { Id = 2, Name = "Stockholm south", NameSv = "Stockholm söder", PostalCodePrefix = "12", DeliveryFee = 69m, MinOrderAmount = 300m },
            new DeliveryZone { Id = 3, Name = "Solna and Sundbyberg", NameSv = "Solna och Sundbyberg", PostalCodePrefix = "17", DeliveryFee = 79m, MinOrderAmount = 400m },
            new DeliveryZone { Id = 4, Name = "Uppsala", NameSv = "Uppsala", PostalCodePrefix = "75", DeliveryFee = 89m, MinOrderAmount = 500m },
        };

        /// <summary>
        /// The drinks on the "Christmas favourites" list in a new database: Tuborg Julebryg, Christkindl Glühwein,
        /// Moët &amp; Chandon Impérial and Aalborg Jubileums Akevitt. After that, admins change the list in the staff room.
        /// </summary>
        public static readonly int[] DefaultFavourites = { 6005, 6028, 6039, 6053 };

        /// <summary>
        /// Real drinks imported once from Open Food Facts by scripts/import-openfoodfacts.py (ids 6001 and up).
        /// Names, brands, volumes, alcohol and photos are real; prices and stock are made up (demo prices in SEK).
        /// The file is embedded in the assembly, so migrations and tests see the same list.
        /// </summary>
        // Static fields are set up in the order they are written, so DefaultFavourites must come before this line.
        public static readonly Product[] ImportedProducts = LoadImported();

        /// <summary>Reads the imported drinks from the JSON file that is built into the program.</summary>
        private static Product[] LoadImported()
        {
            // An "embedded resource" is a file packed inside the compiled program (see BacchusShipping.csproj).
            // A "stream" lets us read the file's bytes.
            using var stream = typeof(SeedData).Assembly.GetManifestResourceStream("BacchusShipping.Data.openfoodfacts-products.json");
            if (stream == null) return Array.Empty<Product>();
            // Turn the JSON text into Product objects. Case-insensitive: "name" in JSON fills the Name property.
            var items = System.Text.Json.JsonSerializer.Deserialize<Product[]>(stream,
                new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            foreach (var p in items)
            {
                p.IsActive = true;
                p.IsFeatured = DefaultFavourites.Contains(p.Id);
            }
            return items;
        }

        /// <summary>Tells EF Core to put all the rows above into the database (called from ApplicationDbContext).</summary>
        public static void Apply(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Category>().HasData(Categories);
            modelBuilder.Entity<Product>().HasData(Products);
            modelBuilder.Entity<Product>().HasData(ImportedProducts);
            modelBuilder.Entity<Campaign>().HasData(Campaigns);
            modelBuilder.Entity<DeliveryZone>().HasData(DeliveryZones);
        }
    }
}
