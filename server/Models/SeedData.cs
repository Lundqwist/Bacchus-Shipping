using Microsoft.EntityFrameworkCore;

namespace BacchusShipping.Models
{
    /// <summary>Categories, drinks, campaigns and delivery zones created by the migrations.</summary>
    public static class SeedData
    {
        public static readonly Category[] Categories =
        {
            new Category { Id = 1, Name = "Beer" },
            new Category { Id = 2, Name = "Wine" },
            new Category { Id = 3, Name = "Cider" },
            new Category { Id = 4, Name = "Spirits" },
            new Category { Id = 5, Name = "Non-alcoholic" },
        };

        private static Product P(int id, int category, string name, string slug, string description,
            decimal price, decimal abv, int ml, int stock) => new Product
        {
            Id = id,
            CategoryId = category,
            Name = name,
            Description = description,
            Price = price,
            ImageUrl = $"/images/products/{slug}.svg",
            AlcoholPercent = abv,
            VolumeMl = ml,
            Stock = stock,
            IsActive = true,
        };

        // Image files are drawn by design/make-assets.py; keep the slugs in step with it.
        public static readonly Product[] Products =
        {
            P(1001, 1, "Lantern Lane Pale Ale", "lantern-lane-pale-ale", "A bright, hoppy pale ale with notes of citrus and biscuit malt. Brewed for long evenings by the fire.", 29m, 5.2m, 330, 120),
            P(1002, 1, "Cobblestone Porter", "cobblestone-porter", "Dark and smooth, with roasted coffee, cocoa and a hint of smoke.", 39m, 6.0m, 330, 80),
            P(1003, 1, "Snowfall Christmas Ale", "snowfall-christmas-ale", "A warming seasonal ale spiced with cinnamon, orange peel and a touch of honey.", 45m, 7.5m, 500, 60),
            P(1004, 1, "Harbour Lager", "harbour-lager", "Crisp, clean and refreshing. The everyday lager for any gathering.", 22m, 4.7m, 330, 200),
            P(1005, 1, "Old Mill Wheat Beer", "old-mill-wheat-beer", "Cloudy and soft, with banana and clove from the traditional yeast.", 35m, 5.0m, 500, 90),
            P(1006, 1, "Foggy Quay IPA", "foggy-quay-ipa", "A hazy IPA bursting with tropical fruit and a gentle bitterness.", 42m, 6.5m, 440, 70),

            P(2001, 2, "Château Bellerive Bordeaux", "chateau-bellerive-bordeaux", "A classic red blend of Merlot and Cabernet with blackcurrant, cedar and soft tannins. Goes well with roast beef and hard cheese.", 159m, 13.5m, 750, 40),
            P(2002, 2, "Riverside Riesling", "riverside-riesling", "Off-dry white with green apple, lime and a long mineral finish. Goes well with spicy food and fish.", 119m, 11.5m, 750, 45),
            P(2003, 2, "Montebello Prosecco", "montebello-prosecco", "Light, fresh bubbles with pear and white flowers. Made for toasts.", 129m, 11.0m, 750, 50),
            P(2004, 2, "Casa del Sol Rioja Reserva", "casa-del-sol-rioja-reserva", "Oak-aged Tempranillo with ripe cherry, vanilla and leather. Goes well with lamb.", 179m, 14.0m, 750, 30),
            P(2005, 2, "Provence Rosé", "provence-rose", "Pale and dry, with strawberry and a hint of herbs. Goes well with salads and seafood.", 139m, 12.5m, 750, 35),
            P(2006, 2, "Winter Glögg", "winter-glogg", "Scandinavian mulled red wine with cardamom, cloves and cinnamon. Serve warm with almonds and raisins.", 99m, 10.0m, 750, 60),

            P(3001, 3, "Orchard Gate Dry Cider", "orchard-gate-dry-cider", "Pressed from crisp late-harvest apples. Dry, tangy and refreshing.", 34m, 5.5m, 500, 80),
            P(3002, 3, "Pear and Elderflower Cider", "pear-elderflower-cider", "Juicy pear lifted by floral elderflower. Best served ice cold.", 29m, 4.5m, 330, 70),
            P(3003, 3, "Bramble Berry Cider", "bramble-berry-cider", "Apple cider with blackberry and raspberry. Sweet, fruity and pink.", 27m, 4.0m, 330, 0),

            P(4001, 4, "Highland Ember 12 Year Single Malt", "highland-ember-12", "Twelve years in oak casks give honey, dried fruit and a whisper of peat smoke.", 649m, 40.0m, 700, 15),
            P(4002, 4, "Copper Still London Dry Gin", "copper-still-gin", "Juniper-forward with lemon peel and coriander. Perfect with tonic.", 399m, 41.5m, 700, 25),
            P(4003, 4, "Nordic Frost Vodka", "nordic-frost-vodka", "Distilled five times from winter wheat for a clean, silky finish.", 349m, 40.0m, 700, 30),
            P(4004, 4, "Captain's Reserve Dark Rum", "captains-reserve-rum", "Rich molasses, toffee and spice from Caribbean barrels.", 379m, 40.0m, 700, 20),
            P(4005, 4, "Grandmother's Christmas Aquavit", "christmas-aquavit", "Caraway and dill with a festive touch of orange. A must on the Christmas table.", 299m, 40.0m, 500, 25),
            P(4006, 4, "Old Bacchus VSOP Cognac", "old-bacchus-vsop", "Smooth and mellow, with apricot, vanilla and toasted oak.", 699m, 40.0m, 700, 10),

            P(5001, 5, "Lantern Lane Alcohol-Free Pale", "lantern-lane-alcohol-free", "All the hoppy flavour of our pale ale, without the alcohol.", 19m, 0.5m, 330, 100),
            P(5002, 5, "Winter Spice Soda", "winter-spice-soda", "A dark, malty Christmas soda with hops and spices.", 15m, 0.0m, 330, 150),
            P(5003, 5, "Premium Tonic Water", "premium-tonic-water", "Crisp quinine tonic, made for gin.", 12m, 0.0m, 200, 150),
            P(5004, 5, "Fiery Ginger Beer", "fiery-ginger-beer", "Spicy ginger with lime. A mixer for rum or a drink on its own.", 15m, 0.0m, 275, 120),
            P(5005, 5, "Alcohol-Free Sparkling White", "alcohol-free-sparkling", "Dealcoholised sparkling wine with green apple and citrus.", 79m, 0.0m, 750, 40),
        };

        public static readonly Campaign[] Campaigns =
        {
            new Campaign { Id = 1, Name = "Autumn Harvest", Description = "5% off everything during the harvest month.", Discount = 5m,
                StartDate = new DateTime(2026, 10, 1), EndDate = new DateTime(2026, 10, 31, 23, 59, 59) },
            new Campaign { Id = 2, Name = "Christmas Cheer", Description = "10% off your whole order, all the way to Christmas Eve.", Discount = 10m,
                StartDate = new DateTime(2026, 12, 1), EndDate = new DateTime(2026, 12, 24, 23, 59, 59) },
            new Campaign { Id = 3, Name = "New Year Bubbles", Description = "15% off to ring in the new year.", Discount = 15m,
                StartDate = new DateTime(2026, 12, 27), EndDate = new DateTime(2027, 1, 1, 23, 59, 59) },
        };

        public static readonly DeliveryZone[] DeliveryZones =
        {
            new DeliveryZone { Id = 1, Name = "Stockholm inner city", PostalCodePrefix = "11", DeliveryFee = 49m, MinOrderAmount = 250m },
            new DeliveryZone { Id = 2, Name = "Stockholm south", PostalCodePrefix = "12", DeliveryFee = 69m, MinOrderAmount = 300m },
            new DeliveryZone { Id = 3, Name = "Solna and Sundbyberg", PostalCodePrefix = "17", DeliveryFee = 79m, MinOrderAmount = 400m },
            new DeliveryZone { Id = 4, Name = "Uppsala", PostalCodePrefix = "75", DeliveryFee = 89m, MinOrderAmount = 500m },
        };

        public static void Apply(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Category>().HasData(Categories);
            modelBuilder.Entity<Product>().HasData(Products);
            modelBuilder.Entity<Campaign>().HasData(Campaigns);
            modelBuilder.Entity<DeliveryZone>().HasData(DeliveryZones);
        }
    }
}
