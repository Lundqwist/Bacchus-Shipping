// EF Core MIGRATION, generated with "dotnet ef migrations add <Name>" (don't edit it by hand).
// A migration is one step of changes to the database: Up() makes the change (create tables,
// add columns, insert seed data), Down() undoes it. Program.cs applies all migrations at start-up
// in Development, so the database always matches the C# classes in the Models folder.
using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace BacchusShipping.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Campaigns",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Discount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    StartDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndDate = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Campaigns", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Categories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DeliveryZones",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PostalCodePrefix = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    DeliveryFee = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    MinOrderAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeliveryZones", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PageViews",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Day = table.Column<DateOnly>(type: "date", nullable: false),
                    Path = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Views = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PageViews", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Username = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Role = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DateOfBirth = table.Column<DateOnly>(type: "date", nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Products",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Price = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ImageUrl = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AlcoholPercent = table.Column<decimal>(type: "decimal(4,1)", precision: 4, scale: 1, nullable: false),
                    VolumeMl = table.Column<int>(type: "int", nullable: false),
                    Stock = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Products", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Products_Categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "Categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Addresses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    DeliveryZoneId = table.Column<int>(type: "int", nullable: false),
                    Street = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PostalCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    City = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Instructions = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Addresses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Addresses_DeliveryZones_DeliveryZoneId",
                        column: x => x.DeliveryZoneId,
                        principalTable: "DeliveryZones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Addresses_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CartItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    Price = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CartItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CartItems_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CartItems_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Orders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    AddressId = table.Column<int>(type: "int", nullable: false),
                    CampaignId = table.Column<int>(type: "int", nullable: true),
                    OrderDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RequestedDeliveryTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Subtotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DeliveryFee = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Orders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Orders_Addresses_AddressId",
                        column: x => x.AddressId,
                        principalTable: "Addresses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Orders_Campaigns_CampaignId",
                        column: x => x.CampaignId,
                        principalTable: "Campaigns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Orders_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Deliveries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderId = table.Column<int>(type: "int", nullable: false),
                    DriverId = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PickedUpAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeliveredAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IdChecked = table.Column<bool>(type: "bit", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Deliveries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Deliveries_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Deliveries_Users_DriverId",
                        column: x => x.DriverId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrderItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderId = table.Column<int>(type: "int", nullable: false),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrderItems_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_OrderItems_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Campaigns",
                columns: new[] { "Id", "Description", "Discount", "EndDate", "Name", "StartDate" },
                values: new object[,]
                {
                    { 1, "5% off everything during the harvest month.", 5m, new DateTime(2026, 10, 31, 23, 59, 59, 0, DateTimeKind.Unspecified), "Autumn Harvest", new DateTime(2026, 10, 1, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 2, "10% off your whole order, all the way to Christmas Eve.", 10m, new DateTime(2026, 12, 24, 23, 59, 59, 0, DateTimeKind.Unspecified), "Christmas Cheer", new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 3, "15% off to ring in the new year.", 15m, new DateTime(2027, 1, 1, 23, 59, 59, 0, DateTimeKind.Unspecified), "New Year Bubbles", new DateTime(2026, 12, 27, 0, 0, 0, 0, DateTimeKind.Unspecified) }
                });

            migrationBuilder.InsertData(
                table: "Categories",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Beer" },
                    { 2, "Wine" },
                    { 3, "Cider" },
                    { 4, "Spirits" },
                    { 5, "Non-alcoholic" }
                });

            migrationBuilder.InsertData(
                table: "DeliveryZones",
                columns: new[] { "Id", "DeliveryFee", "MinOrderAmount", "Name", "PostalCodePrefix" },
                values: new object[,]
                {
                    { 1, 49m, 250m, "Stockholm inner city", "11" },
                    { 2, 69m, 300m, "Stockholm south", "12" },
                    { 3, 79m, 400m, "Solna and Sundbyberg", "17" },
                    { 4, 89m, 500m, "Uppsala", "75" }
                });

            migrationBuilder.InsertData(
                table: "Products",
                columns: new[] { "Id", "AlcoholPercent", "CategoryId", "Description", "ImageUrl", "IsActive", "Name", "Price", "Stock", "VolumeMl" },
                values: new object[,]
                {
                    { 1001, 5.2m, 1, "A bright, hoppy pale ale with notes of citrus and biscuit malt. Brewed for long evenings by the fire.", "/images/products/lantern-lane-pale-ale.svg", true, "Lantern Lane Pale Ale", 29m, 120, 330 },
                    { 1002, 6.0m, 1, "Dark and smooth, with roasted coffee, cocoa and a hint of smoke.", "/images/products/cobblestone-porter.svg", true, "Cobblestone Porter", 39m, 80, 330 },
                    { 1003, 7.5m, 1, "A warming seasonal ale spiced with cinnamon, orange peel and a touch of honey.", "/images/products/snowfall-christmas-ale.svg", true, "Snowfall Christmas Ale", 45m, 60, 500 },
                    { 1004, 4.7m, 1, "Crisp, clean and refreshing. The everyday lager for any gathering.", "/images/products/harbour-lager.svg", true, "Harbour Lager", 22m, 200, 330 },
                    { 1005, 5.0m, 1, "Cloudy and soft, with banana and clove from the traditional yeast.", "/images/products/old-mill-wheat-beer.svg", true, "Old Mill Wheat Beer", 35m, 90, 500 },
                    { 1006, 6.5m, 1, "A hazy IPA bursting with tropical fruit and a gentle bitterness.", "/images/products/foggy-quay-ipa.svg", true, "Foggy Quay IPA", 42m, 70, 440 },
                    { 2001, 13.5m, 2, "A classic red blend of Merlot and Cabernet with blackcurrant, cedar and soft tannins. Goes well with roast beef and hard cheese.", "/images/products/chateau-bellerive-bordeaux.svg", true, "Château Bellerive Bordeaux", 159m, 40, 750 },
                    { 2002, 11.5m, 2, "Off-dry white with green apple, lime and a long mineral finish. Goes well with spicy food and fish.", "/images/products/riverside-riesling.svg", true, "Riverside Riesling", 119m, 45, 750 },
                    { 2003, 11.0m, 2, "Light, fresh bubbles with pear and white flowers. Made for toasts.", "/images/products/montebello-prosecco.svg", true, "Montebello Prosecco", 129m, 50, 750 },
                    { 2004, 14.0m, 2, "Oak-aged Tempranillo with ripe cherry, vanilla and leather. Goes well with lamb.", "/images/products/casa-del-sol-rioja-reserva.svg", true, "Casa del Sol Rioja Reserva", 179m, 30, 750 },
                    { 2005, 12.5m, 2, "Pale and dry, with strawberry and a hint of herbs. Goes well with salads and seafood.", "/images/products/provence-rose.svg", true, "Provence Rosé", 139m, 35, 750 },
                    { 2006, 10.0m, 2, "Scandinavian mulled red wine with cardamom, cloves and cinnamon. Serve warm with almonds and raisins.", "/images/products/winter-glogg.svg", true, "Winter Glögg", 99m, 60, 750 },
                    { 3001, 5.5m, 3, "Pressed from crisp late-harvest apples. Dry, tangy and refreshing.", "/images/products/orchard-gate-dry-cider.svg", true, "Orchard Gate Dry Cider", 34m, 80, 500 },
                    { 3002, 4.5m, 3, "Juicy pear lifted by floral elderflower. Best served ice cold.", "/images/products/pear-elderflower-cider.svg", true, "Pear and Elderflower Cider", 29m, 70, 330 },
                    { 3003, 4.0m, 3, "Apple cider with blackberry and raspberry. Sweet, fruity and pink.", "/images/products/bramble-berry-cider.svg", true, "Bramble Berry Cider", 27m, 0, 330 },
                    { 4001, 40.0m, 4, "Twelve years in oak casks give honey, dried fruit and a whisper of peat smoke.", "/images/products/highland-ember-12.svg", true, "Highland Ember 12 Year Single Malt", 649m, 15, 700 },
                    { 4002, 41.5m, 4, "Juniper-forward with lemon peel and coriander. Perfect with tonic.", "/images/products/copper-still-gin.svg", true, "Copper Still London Dry Gin", 399m, 25, 700 },
                    { 4003, 40.0m, 4, "Distilled five times from winter wheat for a clean, silky finish.", "/images/products/nordic-frost-vodka.svg", true, "Nordic Frost Vodka", 349m, 30, 700 },
                    { 4004, 40.0m, 4, "Rich molasses, toffee and spice from Caribbean barrels.", "/images/products/captains-reserve-rum.svg", true, "Captain's Reserve Dark Rum", 379m, 20, 700 },
                    { 4005, 40.0m, 4, "Caraway and dill with a festive touch of orange. A must on the Christmas table.", "/images/products/christmas-aquavit.svg", true, "Grandmother's Christmas Aquavit", 299m, 25, 500 },
                    { 4006, 40.0m, 4, "Smooth and mellow, with apricot, vanilla and toasted oak.", "/images/products/old-bacchus-vsop.svg", true, "Old Bacchus VSOP Cognac", 699m, 10, 700 },
                    { 5001, 0.5m, 5, "All the hoppy flavour of our pale ale, without the alcohol.", "/images/products/lantern-lane-alcohol-free.svg", true, "Lantern Lane Alcohol-Free Pale", 19m, 100, 330 },
                    { 5002, 0.0m, 5, "A dark, malty Christmas soda with hops and spices.", "/images/products/winter-spice-soda.svg", true, "Winter Spice Soda", 15m, 150, 330 },
                    { 5003, 0.0m, 5, "Crisp quinine tonic, made for gin.", "/images/products/premium-tonic-water.svg", true, "Premium Tonic Water", 12m, 150, 200 },
                    { 5004, 0.0m, 5, "Spicy ginger with lime. A mixer for rum or a drink on its own.", "/images/products/fiery-ginger-beer.svg", true, "Fiery Ginger Beer", 15m, 120, 275 },
                    { 5005, 0.0m, 5, "Dealcoholised sparkling wine with green apple and citrus.", "/images/products/alcohol-free-sparkling.svg", true, "Alcohol-Free Sparkling White", 79m, 40, 750 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Addresses_DeliveryZoneId",
                table: "Addresses",
                column: "DeliveryZoneId");

            migrationBuilder.CreateIndex(
                name: "IX_Addresses_UserId",
                table: "Addresses",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_CartItems_ProductId",
                table: "CartItems",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_CartItems_UserId",
                table: "CartItems",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Deliveries_DriverId",
                table: "Deliveries",
                column: "DriverId");

            migrationBuilder.CreateIndex(
                name: "IX_Deliveries_OrderId",
                table: "Deliveries",
                column: "OrderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_OrderId",
                table: "OrderItems",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_ProductId",
                table: "OrderItems",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_AddressId",
                table: "Orders",
                column: "AddressId");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_CampaignId",
                table: "Orders",
                column: "CampaignId");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_UserId",
                table: "Orders",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_PageViews_Day_Path",
                table: "PageViews",
                columns: new[] { "Day", "Path" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Products_CategoryId",
                table: "Products",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_Users_Email",
                table: "Users",
                column: "Email");

            migrationBuilder.CreateIndex(
                name: "IX_Users_Username",
                table: "Users",
                column: "Username",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CartItems");

            migrationBuilder.DropTable(
                name: "Deliveries");

            migrationBuilder.DropTable(
                name: "OrderItems");

            migrationBuilder.DropTable(
                name: "PageViews");

            migrationBuilder.DropTable(
                name: "Orders");

            migrationBuilder.DropTable(
                name: "Products");

            migrationBuilder.DropTable(
                name: "Addresses");

            migrationBuilder.DropTable(
                name: "Campaigns");

            migrationBuilder.DropTable(
                name: "Categories");

            migrationBuilder.DropTable(
                name: "DeliveryZones");

            migrationBuilder.DropTable(
                name: "Users");
        }
    }
}
