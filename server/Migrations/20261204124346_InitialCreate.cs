using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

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
            migrationBuilder.AlterDatabase()
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Campaigns",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    Name = table.Column<string>(type: "longtext", nullable: false),
                    NameSv = table.Column<string>(type: "longtext", nullable: true),
                    Description = table.Column<string>(type: "longtext", nullable: false),
                    DescriptionSv = table.Column<string>(type: "longtext", nullable: true),
                    Discount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    StartDate = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    EndDate = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Campaigns", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Categories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    Name = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false),
                    NameSv = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categories", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "DeliveryZones",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    Name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    NameSv = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: true),
                    PostalCodePrefix = table.Column<string>(type: "varchar(10)", maxLength: 10, nullable: false),
                    DeliveryFee = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    MinOrderAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeliveryZones", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "PageViews",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    Day = table.Column<DateOnly>(type: "date", nullable: false),
                    Path = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    Views = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PageViews", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    Username = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false),
                    Email = table.Column<string>(type: "varchar(256)", maxLength: 256, nullable: false),
                    PasswordHash = table.Column<string>(type: "longtext", nullable: false),
                    Role = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    DateOfBirth = table.Column<DateOnly>(type: "date", nullable: false),
                    Phone = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Products",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "longtext", nullable: false),
                    DescriptionSv = table.Column<string>(type: "longtext", nullable: true),
                    Price = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ImageUrl = table.Column<string>(type: "longtext", nullable: false),
                    AlcoholPercent = table.Column<decimal>(type: "decimal(4,1)", precision: 4, scale: 1, nullable: false),
                    VolumeMl = table.Column<int>(type: "int", nullable: false),
                    Stock = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    IsFeatured = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    Brand = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: true),
                    Barcode = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: true),
                    SourceUrl = table.Column<string>(type: "varchar(300)", maxLength: 300, nullable: true),
                    ImageCredit = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: true)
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
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Addresses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    DeliveryZoneId = table.Column<int>(type: "int", nullable: false),
                    Street = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    PostalCode = table.Column<string>(type: "varchar(10)", maxLength: 10, nullable: false),
                    City = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    Instructions = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true)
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
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "CartItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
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
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Orders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    AddressId = table.Column<int>(type: "int", nullable: false),
                    CampaignId = table.Column<int>(type: "int", nullable: true),
                    OrderDate = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    RequestedDeliveryTime = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    Status = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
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
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Deliveries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    OrderId = table.Column<int>(type: "int", nullable: false),
                    DriverId = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    PickedUpAt = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    DeliveredAt = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    IdChecked = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    Notes = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true)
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
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "OrderItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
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
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.InsertData(
                table: "Campaigns",
                columns: new[] { "Id", "Description", "DescriptionSv", "Discount", "EndDate", "Name", "NameSv", "StartDate" },
                values: new object[,]
                {
                    { 1, "5% off everything during the harvest month.", "5 % rabatt på allt under skördemånaden.", 5m, new DateTime(2026, 10, 31, 23, 59, 59, 0, DateTimeKind.Unspecified), "Autumn Harvest", "Höstskörd", new DateTime(2026, 10, 1, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 2, "10% off your whole order, all the way to Christmas Eve.", "10 % rabatt på hela beställningen, ända fram till julafton.", 10m, new DateTime(2026, 12, 24, 23, 59, 59, 0, DateTimeKind.Unspecified), "Christmas Cheer", "Julglädje", new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 3, "15% off to ring in the new year.", "15 % rabatt när vi ringer in det nya året.", 15m, new DateTime(2027, 1, 1, 23, 59, 59, 0, DateTimeKind.Unspecified), "New Year Bubbles", "Nyårsbubbel", new DateTime(2026, 12, 27, 0, 0, 0, 0, DateTimeKind.Unspecified) }
                });

            migrationBuilder.InsertData(
                table: "Categories",
                columns: new[] { "Id", "Name", "NameSv" },
                values: new object[,]
                {
                    { 1, "Beer", "Öl" },
                    { 2, "Wine", "Vin" },
                    { 3, "Cider", "Cider" },
                    { 4, "Spirits", "Sprit" },
                    { 5, "Non-alcoholic", "Alkoholfritt" }
                });

            migrationBuilder.InsertData(
                table: "DeliveryZones",
                columns: new[] { "Id", "DeliveryFee", "MinOrderAmount", "Name", "NameSv", "PostalCodePrefix" },
                values: new object[,]
                {
                    { 1, 49m, 250m, "Stockholm inner city", "Stockholms innerstad", "11" },
                    { 2, 69m, 300m, "Stockholm south", "Stockholm söder", "12" },
                    { 3, 79m, 400m, "Solna and Sundbyberg", "Solna och Sundbyberg", "17" },
                    { 4, 89m, 500m, "Uppsala", "Uppsala", "75" }
                });

            migrationBuilder.InsertData(
                table: "Products",
                columns: new[] { "Id", "AlcoholPercent", "Barcode", "Brand", "CategoryId", "Description", "DescriptionSv", "ImageCredit", "ImageUrl", "IsActive", "IsFeatured", "Name", "Price", "SourceUrl", "Stock", "VolumeMl" },
                values: new object[,]
                {
                    { 1001, 5.2m, null, null, 1, "A bright, hoppy pale ale with notes of citrus and biscuit malt. Brewed for long evenings by the fire.", "En klar och humlig pale ale med toner av citrus och kexig malt. Bryggd för långa kvällar vid brasan.", null, "/images/products/lantern-lane-pale-ale.svg", false, false, "Lantern Lane Pale Ale", 29m, null, 120, 330 },
                    { 1002, 6.0m, null, null, 1, "Dark and smooth, with roasted coffee, cocoa and a hint of smoke.", "Mörk och mjuk, med rostat kaffe, kakao och en aning rök.", null, "/images/products/cobblestone-porter.svg", false, false, "Cobblestone Porter", 39m, null, 80, 330 },
                    { 1003, 7.5m, null, null, 1, "A warming seasonal ale spiced with cinnamon, orange peel and a touch of honey.", "En värmande säsongsöl kryddad med kanel, apelsinskal och en touch av honung.", null, "/images/products/snowfall-christmas-ale.svg", false, false, "Snowfall Christmas Ale", 45m, null, 60, 500 },
                    { 1004, 4.7m, null, null, 1, "Crisp, clean and refreshing. The everyday lager for any gathering.", "Frisk, ren och läskande. Vardagslagern för alla tillfällen.", null, "/images/products/harbour-lager.svg", false, false, "Harbour Lager", 22m, null, 200, 330 },
                    { 1005, 5.0m, null, null, 1, "Cloudy and soft, with banana and clove from the traditional yeast.", "Grumlig och mjuk, med banan och nejlika från den traditionella jästen.", null, "/images/products/old-mill-wheat-beer.svg", false, false, "Old Mill Wheat Beer", 35m, null, 90, 500 },
                    { 1006, 6.5m, null, null, 1, "A hazy IPA bursting with tropical fruit and a gentle bitterness.", "En disig IPA full av tropisk frukt och en mild beska.", null, "/images/products/foggy-quay-ipa.svg", false, false, "Foggy Quay IPA", 42m, null, 70, 440 },
                    { 2001, 13.5m, null, null, 2, "A classic red blend of Merlot and Cabernet with blackcurrant, cedar and soft tannins. Goes well with roast beef and hard cheese.", "En klassisk röd blend av Merlot och Cabernet med svarta vinbär, ceder och mjuka tanniner. Passar till rostbiff och hårdost.", null, "/images/products/chateau-bellerive-bordeaux.svg", false, false, "Château Bellerive Bordeaux", 159m, null, 40, 750 },
                    { 2002, 11.5m, null, null, 2, "Off-dry white with green apple, lime and a long mineral finish. Goes well with spicy food and fish.", "Halvtorrt vitt vin med grönt äpple, lime och en lång mineralisk eftersmak. Passar till kryddstark mat och fisk.", null, "/images/products/riverside-riesling.svg", false, false, "Riverside Riesling", 119m, null, 45, 750 },
                    { 2003, 11.0m, null, null, 2, "Light, fresh bubbles with pear and white flowers. Made for toasts.", "Lätta, friska bubblor med päron och vita blommor. Gjord för att skåla i.", null, "/images/products/montebello-prosecco.svg", false, false, "Montebello Prosecco", 129m, null, 50, 750 },
                    { 2004, 14.0m, null, null, 2, "Oak-aged Tempranillo with ripe cherry, vanilla and leather. Goes well with lamb.", "Ekfatslagrad Tempranillo med mogna körsbär, vanilj och läder. Passar till lamm.", null, "/images/products/casa-del-sol-rioja-reserva.svg", false, false, "Casa del Sol Rioja Reserva", 179m, null, 30, 750 },
                    { 2005, 12.5m, null, null, 2, "Pale and dry, with strawberry and a hint of herbs. Goes well with salads and seafood.", "Ljus och torr, med jordgubbe och en antydan av örter. Passar till sallader och skaldjur.", null, "/images/products/provence-rose.svg", false, false, "Provence Rosé", 139m, null, 35, 750 },
                    { 2006, 10.0m, null, null, 2, "Scandinavian mulled red wine with cardamom, cloves and cinnamon. Serve warm with almonds and raisins.", "Rött vinglögg med kardemumma, nejlika och kanel. Serveras varm med mandel och russin.", null, "/images/products/winter-glogg.svg", false, false, "Winter Glögg", 99m, null, 60, 750 },
                    { 3001, 5.5m, null, null, 3, "Pressed from crisp late-harvest apples. Dry, tangy and refreshing.", "Pressad av krispiga, senskördade äpplen. Torr, syrlig och läskande.", null, "/images/products/orchard-gate-dry-cider.svg", false, false, "Orchard Gate Dry Cider", 34m, null, 80, 500 },
                    { 3002, 4.5m, null, null, 3, "Juicy pear lifted by floral elderflower. Best served ice cold.", "Saftigt päron lyft av blommig fläder. Godast iskall.", null, "/images/products/pear-elderflower-cider.svg", false, false, "Pear and Elderflower Cider", 29m, null, 70, 330 },
                    { 3003, 4.0m, null, null, 3, "Apple cider with blackberry and raspberry. Sweet, fruity and pink.", "Äppelcider med björnbär och hallon. Söt, fruktig och rosa.", null, "/images/products/bramble-berry-cider.svg", false, false, "Bramble Berry Cider", 27m, null, 0, 330 },
                    { 4001, 40.0m, null, null, 4, "Twelve years in oak casks give honey, dried fruit and a whisper of peat smoke.", "Tolv år på ekfat ger honung, torkad frukt och en viskning av torvrök.", null, "/images/products/highland-ember-12.svg", false, false, "Highland Ember 12 Year Single Malt", 649m, null, 15, 700 },
                    { 4002, 41.5m, null, null, 4, "Juniper-forward with lemon peel and coriander. Perfect with tonic.", "Tydlig enbärston med citronskal och koriander. Perfekt med tonic.", null, "/images/products/copper-still-gin.svg", false, false, "Copper Still London Dry Gin", 399m, null, 25, 700 },
                    { 4003, 40.0m, null, null, 4, "Distilled five times from winter wheat for a clean, silky finish.", "Destillerad fem gånger av vintervete för en ren och silkeslen avslutning.", null, "/images/products/nordic-frost-vodka.svg", false, false, "Nordic Frost Vodka", 349m, null, 30, 700 },
                    { 4004, 40.0m, null, null, 4, "Rich molasses, toffee and spice from Caribbean barrels.", "Fyllig melass, kola och kryddor från karibiska fat.", null, "/images/products/captains-reserve-rum.svg", false, false, "Captain's Reserve Dark Rum", 379m, null, 20, 700 },
                    { 4005, 40.0m, null, null, 4, "Caraway and dill with a festive touch of orange. A must on the Christmas table.", "Kummin och dill med en festlig touch av apelsin. Ett måste på julbordet.", null, "/images/products/christmas-aquavit.svg", false, false, "Grandmother's Christmas Aquavit", 299m, null, 25, 500 },
                    { 4006, 40.0m, null, null, 4, "Smooth and mellow, with apricot, vanilla and toasted oak.", "Len och mjuk, med aprikos, vanilj och rostad ek.", null, "/images/products/old-bacchus-vsop.svg", false, false, "Old Bacchus VSOP Cognac", 699m, null, 10, 700 },
                    { 5001, 0.5m, null, null, 5, "All the hoppy flavour of our pale ale, without the alcohol.", "All den humliga smaken från vår pale ale, utan alkohol.", null, "/images/products/lantern-lane-alcohol-free.svg", false, false, "Lantern Lane Alcohol-Free Pale", 19m, null, 100, 330 },
                    { 5002, 0.0m, null, null, 5, "A dark, malty Christmas soda with hops and spices.", "En mörk och maltig julmust med humle och kryddor.", null, "/images/products/winter-spice-soda.svg", false, false, "Winter Spice Soda", 15m, null, 150, 330 },
                    { 5003, 0.0m, null, null, 5, "Crisp quinine tonic, made for gin.", "Frisk tonic med kinin, gjord för gin.", null, "/images/products/premium-tonic-water.svg", false, false, "Premium Tonic Water", 12m, null, 150, 200 },
                    { 5004, 0.0m, null, null, 5, "Spicy ginger with lime. A mixer for rum or a drink on its own.", "Het ingefära med lime. Blanda med rom eller drick den som den är.", null, "/images/products/fiery-ginger-beer.svg", false, false, "Fiery Ginger Beer", 15m, null, 120, 275 },
                    { 5005, 0.0m, null, null, 5, "Dealcoholised sparkling wine with green apple and citrus.", "Avalkoholiserat mousserande vin med grönt äpple och citrus.", null, "/images/products/alcohol-free-sparkling.svg", false, false, "Alcohol-Free Sparkling White", 79m, null, 40, 750 },
                    { 6001, 5.0m, "87120332", "Amstel", 1, "Lager from Amstel. 5% alcohol, 500 ml can.", "Ljus lager från Amstel. 5 % alkohol, burk på 500 ml.", "sebleouf", "/images/products/off/87120332.jpg", true, false, "Amstel Bier", 37m, "https://world.openfoodfacts.org/product/87120332", 121, 500 },
                    { 6002, 5.9m, "7311100394221", "Bron", 1, "India pale ale from Bron. 5.9% alcohol, 500 ml bottle.", "India pale ale från Bron. 5,9 % alkohol, flaska på 500 ml. Ingredienser: Vatten, korn malt, humle, jäst.", "aquilax", "/images/products/off/7311100394221.jpg", true, false, "Bron India Pale Ale", 33m, "https://world.openfoodfacts.org/product/7311100394221", 150, 500 },
                    { 6003, 5.5m, "7310070004246", "Brooklyn Brewery", 1, "India pale ale from Brooklyn Brewery. 5.5% alcohol, 330 ml bottle. Ingredients: Water, malted barley, hops.", "India pale ale från Brooklyn Brewery. 5,5 % alkohol, flaska på 330 ml. Ingredienser: Vatten, kornmalt, humle.", "pierredh", "/images/products/off/7310070004246.jpg", true, false, "Brooklyn Brewery Defender IPA", 27m, "https://world.openfoodfacts.org/product/7310070004246", 8, 330 },
                    { 6004, 3.5m, "7310070002402", "Carlsberg", 1, "Pilsner from Carlsberg. 3.5% alcohol, 330 ml can.", "Pilsner från Carlsberg. 3,5 % alkohol, burk på 330 ml. Ingredienser: Vatten, kornmalt.", "ompopo", "/images/products/off/7310070002402.jpg", true, false, "Carlsberg Pilsner", 26m, "https://world.openfoodfacts.org/product/7310070002402", 102, 330 },
                    { 6005, 5.6m, "57008325", "Carlsberg", 1, "Christmas beer from Carlsberg. 5.6% alcohol, 330 ml bottle. Ingredients: Water, barley malt, barley, liquorice and hops.", "Julöl från Carlsberg. 5,6 % alkohol, flaska på 330 ml.", "ompopo", "/images/products/off/57008325.jpg", true, true, "Carlsberg Tuborg julebryg", 22m, "https://world.openfoodfacts.org/product/57008325", 99, 330 },
                    { 6006, 9.0m, "5410908000036", "Chimay", 1, "Belgian dark ale from Chimay. 9% alcohol, 330 ml bottle.", "Belgisk mörk ale från Chimay. 9 % alkohol, flaska på 330 ml.", "lukeh", "/images/products/off/5410908000036.jpg", true, false, "Chimay Blue", 25m, "https://world.openfoodfacts.org/product/5410908000036", 38, 330 },
                    { 6007, 3.5m, "7310070752116", null, 1, "Porter. 3.5% alcohol, 500 ml bottle.", "Porter. 3,5 % alkohol, flaska på 500 ml. Ingredienser: Vatten, kornmalt, socker, humle, kornmaltextrakt.", "sebleouf", "/images/products/off/7310070752116.jpg", true, false, "D. Carnegie & Co. Porter", 37m, "https://world.openfoodfacts.org/product/7310070752116", 8, 500 },
                    { 6008, 6.4m, "7350015140127", "Duckpond Brewing", 1, "India pale ale from Duckpond Brewing. 6.4% alcohol, 330 ml can.", "India pale ale från Duckpond Brewing. 6,4 % alkohol, burk på 330 ml. Ingredienser: Malt från korn, vete & havre.", "sebleouf", "/images/products/off/7350015140127.jpg", true, false, "Duckpond Brewing Boogie IPA", 24m, "https://world.openfoodfacts.org/product/7350015140127", 116, 330 },
                    { 6009, 5.0m, "4072700003649", "Franziskaner", 1, "Wheat beer from Franziskaner, made in Germany. 5% alcohol, 500 ml bottle. Ingredients: Water, wheat malt, barley malt, yeast, hop extract.", "Veteöl från Franziskaner, tillverkad i Tyskland. 5 % alkohol, flaska på 500 ml. Ingredienser: Vatten, vete, korn, jäst, humleextrakt.", "aleene", "/images/products/off/4072700003649.jpg", true, false, "Franziskaner Weissbier", 35m, "https://world.openfoodfacts.org/product/4072700003649", 139, 500 },
                    { 6010, 4.2m, "5000213101223", "Guinness", 1, "Stout from Guinness. 4.2% alcohol, 500 ml can.", "Stout från Guinness. 4,2 % alkohol, burk på 500 ml.", "pootisman", "/images/products/off/5000213101223.jpg", true, false, "Guinness Draught", 38m, "https://world.openfoodfacts.org/product/5000213101223", 95, 500 },
                    { 6011, 4.9m, "5410228158424", "Hoegaarden", 1, "Wheat beer from Hoegaarden. 4.9% alcohol, 750 ml bottle. Ingredients: Malted barley , wheat, coriander, orange peel.", "Veteöl från Hoegaarden. 4,9 % alkohol, flaska på 750 ml. Ingredienser: Korn - och vetemalt.", "andre", "/images/products/off/5410228158424.jpg", true, false, "Hoegaarden Blanche", 50m, "https://world.openfoodfacts.org/product/5410228158424", 74, 750 },
                    { 6012, 6.2m, "0723830000100", "Lagunitas", 1, "India pale ale from Lagunitas. 6.2% alcohol, 355 ml bottle. Ingredients: Barley malt, wheat.", "India pale ale från Lagunitas. 6,2 % alkohol, flaska på 355 ml. Ingredienser: Kornmalt, vete.", "pierredh", "/images/products/off/0723830000100.jpg", true, false, "Lagunitas IPA", 27m, "https://world.openfoodfacts.org/product/0723830000100", 28, 355 },
                    { 6013, 7.5m, "0723830000216", "Lagunitas", 1, "Beer from Lagunitas. 7.5% alcohol, 355 ml bottle. Ingredients: Beer. Contains: barley malt, wheat.", "Öl från Lagunitas. 7,5 % alkohol, flaska på 355 ml. Ingredienser: Kornmalt, vete.", "pierredh", "/images/products/off/0723830000216.jpg", true, false, "Lagunitas Little Sumpin'", 29m, "https://world.openfoodfacts.org/product/0723830000216", 141, 355 },
                    { 6014, 6.0m, "5410228201144", "Leffe", 1, "Christmas beer from Leffe. 6% alcohol, 250 ml bottle.", "Julöl från Leffe. 6 % alkohol, flaska på 250 ml.", "openfoodfacts-contributors", "/images/products/off/5410228201144.jpg", true, false, "Leffe Bière de Noël", 22m, "https://world.openfoodfacts.org/product/5410228201144", 141, 250 },
                    { 6015, 6.6m, "5410228102762", "Leffe", 1, "Lager from Leffe. 6.6% alcohol, 750 ml bottle.", "Ljus lager från Leffe. 6,6 % alkohol, flaska på 750 ml.", "tacinte", "/images/products/off/5410228102762.jpg", true, false, "Leffe Blonde", 46m, "https://world.openfoodfacts.org/product/5410228102762", 4, 750 },
                    { 6016, 4.7m, "4012852101312", "Lammsbräu", 1, "Lager from Lammsbräu, made in Germany. 4.7% alcohol, 330 ml bottle. Ingredients: Natural mineral water, organic barley malt, organic natural hops.", "Ljus lager från Lammsbräu, tillverkad i Tyskland. 4,7 % alkohol, flaska på 330 ml. Ingredienser: Naturligt mineral vatten, ekologiskt korn malt, ekologiskt humle.", "kiliweb", "/images/products/off/4012852101312.jpg", true, false, "Neumarkter Lammsbräu Organic Lager", 22m, "https://world.openfoodfacts.org/product/4012852101312", 104, 330 },
                    { 6017, 5.3m, "7310401006925", "Norrlands Guld", 1, "Lager from Norrlands Guld. 5.3% alcohol, 330 ml bottle.", "Ljus lager från Norrlands Guld. 5,3 % alkohol, flaska på 330 ml.", "ompopo", "/images/products/off/7310401006925.jpg", true, false, "Norrlands Guld", 25m, "https://world.openfoodfacts.org/product/7310401006925", 75, 330 },
                    { 6018, 4.9m, "4304493267879", "Perlenbacher", 1, "Pilsner from Perlenbacher, made in Germany. 4.9% alcohol, 500 ml can.", "Pilsner från Perlenbacher, tillverkad i Tyskland. 4,9 % alkohol, burk på 500 ml.", "benbenben", "/images/products/off/4304493267879.jpg", true, false, "Perlenbacher Pilsner", 37m, "https://world.openfoodfacts.org/product/4304493267879", 20, 500 },
                    { 6019, 4.9m, "7792798007547", "Quilmes", 1, "Beer from Quilmes, made in Argentina. 4.9% alcohol, 340 ml bottle. Ingredients: Water, barley malt, adjunct, hop, antioxidant (E224).", "Öl från Quilmes, tillverkad i Argentina. 4,9 % alkohol, flaska på 340 ml. Ingredienser: Vatten, kornmalt, huml och jäst.", "foodless", "/images/products/off/7792798007547.jpg", true, false, "Quilmes Cerveza", 22m, "https://world.openfoodfacts.org/product/7792798007547", 103, 340 },
                    { 6020, 6.0m, "7350034019343", "Sigtuna", 1, "Pale ale from Sigtuna. 6% alcohol, 330 ml bottle.", "Pale ale från Sigtuna. 6 % alkohol, flaska på 330 ml.", "panieravide", "/images/products/off/7350034019343.jpg", true, false, "Sigtuna Winter IPA", 30m, "https://world.openfoodfacts.org/product/7350034019343", 146, 330 },
                    { 6021, 7.5m, "7393714574770", "Kopparbergs Bryggeri", 1, "Beer from Kopparbergs Bryggeri. 7.5% alcohol, 500 ml bottle.", "Öl från Kopparbergs Bryggeri. 7,5 % alkohol, flaska på 500 ml.", "openfoodfacts-contributors", "/images/products/off/7393714574770.jpg", true, false, "Sofiero Original", 44m, "https://world.openfoodfacts.org/product/7393714574770", 29, 500 },
                    { 6022, 5.4m, "7310401054070", "Spendrups", 1, "Lager from Spendrups, made in Sweden. 5.4% alcohol, 330 ml bottle. Ingredients: Water, barley malt, hops, yeast.", "Ljus lager från Spendrups, tillverkad i Sverige. 5,4 % alkohol, flaska på 330 ml. Ingredienser: Vatten, kornmalt, humle, jäst.", "tirbon", "/images/products/off/7310401054070.jpg", true, false, "Spendrups Lucky Bait", 29m, "https://world.openfoodfacts.org/product/7310401054070", 80, 330 },
                    { 6023, 13.5m, "0085000017746", "Apothic", 2, "Red wine from Apothic, made in the United States. 13.5% alcohol, 750 ml bottle. Ingredients: Wine, sulfur dioxide.", "Rött vin från Apothic, tillverkad i USA. 13,5 % alkohol, flaska på 750 ml.", "ljuhasz", "/images/products/off/0085000017746.jpg", true, false, "Apothic Red", 109m, "https://world.openfoodfacts.org/product/0085000017746", 8, 750 },
                    { 6024, 13.0m, "3262151637758", "Baron Philippe de Rothschild", 2, "Red wine from Baron Philippe de Rothschild, made in France. 13% alcohol, 750 ml bottle.", "Rött vin från Baron Philippe de Rothschild, tillverkad i Frankrike. 13 % alkohol, flaska på 750 ml.", "openfoodfacts-contributors", "/images/products/off/3262151637758.jpg", true, false, "Baron Philippe de Rothschild Mouton Cadet", 109m, "https://world.openfoodfacts.org/product/3262151637758", 128, 750 },
                    { 6025, 10.5m, "8008530008673", "Cantine Caviro", 2, "White wine from Cantine Caviro, made in Italy. 10.5% alcohol, 1000 ml bottle.", "Vitt vin från Cantine Caviro, tillverkad i Italien. 10,5 % alkohol, flaska på 1000 ml.", "damicosta02", "/images/products/off/8008530008673.jpg", true, false, "Cantine Caviro Vino bianco d'Italia", 139m, "https://world.openfoodfacts.org/product/8008530008673", 71, 1000 },
                    { 6026, 13.5m, "7804320303178", "Casillero del Diablo", 2, "Red wine from Casillero del Diablo, made in Chile. 13.5% alcohol, 750 ml bottle.", "Rött vin från Casillero del Diablo, tillverkad i Chile. 13,5 % alkohol, flaska på 750 ml.", "nutria-chile", "/images/products/off/7804320303178.jpg", true, false, "Casillero del Diablo Reserva Cabernet Sauvignon", 119m, "https://world.openfoodfacts.org/product/7804320303178", 85, 750 },
                    { 6027, 11.0m, "3438931010411", "Charles Volner", 2, "Sparkling wine from Charles Volner. 11% alcohol, 750 ml bottle.", "Mousserande vin från Charles Volner. 11 % alkohol, flaska på 750 ml.", "miles67off", "/images/products/off/3438931010411.jpg", true, false, "Charles Volner Blanc de Blancs Brut", 119m, "https://world.openfoodfacts.org/product/3438931010411", 53, 750 },
                    { 6028, 9.2m, "4304493261709", "Christkindl", 2, "Mulled wine (glögg) from Christkindl, made in Germany. 9.2% alcohol, 1000 ml bottle. Ingredients: Red wine (st sites) (90%), glucose actose syrup natural favouring, clove extract, cinnamon exact orange era and lemon peel extracts.", "Glögg från Christkindl, tillverkad i Tyskland. 9,2 % alkohol, flaska på 1000 ml.", "ollebolle", "/images/products/off/4304493261709.jpg", true, true, "Christkindl Glühwein", 159m, "https://world.openfoodfacts.org/product/4304493261709", 114, 1000 },
                    { 6029, 10.5m, "8001120907974", "Coop", 2, "White wine from Coop, made in Italy. 10.5% alcohol, 250 ml bottle. Ingredients: White wine, sulphites.", "Vitt vin från Coop, tillverkad i Italien. 10,5 % alkohol, flaska på 250 ml.", "kiliweb", "/images/products/off/8001120907974.jpg", true, false, "Coop Vino Bianco", 50m, "https://world.openfoodfacts.org/product/8001120907974", 43, 250 },
                    { 6030, 14.0m, "3536650501002", "E. Guigal", 2, "Red wine from E. Guigal, made in France. 14% alcohol, 750 ml bottle.", "Rött vin från E. Guigal, tillverkad i Frankrike. 14 % alkohol, flaska på 750 ml.", "openfood-ch-import", "/images/products/off/3536650501002.jpg", true, false, "E. Guigal Côtes du Rhône", 109m, "https://world.openfoodfacts.org/product/3536650501002", 26, 750 },
                    { 6031, 9.5m, "4061464823075", "Hauser", 2, "Mulled wine (glögg) from Hauser. 9.5% alcohol, 1000 ml bottle.", "Glögg från Hauser. 9,5 % alkohol, flaska på 1000 ml.", "professordoc", "/images/products/off/4061464823075.jpg", true, false, "Hauser White Glühwein", 139m, "https://world.openfoodfacts.org/product/4061464823075", 85, 1000 },
                    { 6032, 12.0m, "7315121935883", "IKEA", 2, "Mulled wine (glögg) from IKEA, made in Germany. 12% alcohol, 750 ml bottle.", "Glögg från IKEA, tillverkad i Tyskland. 12 % alkohol, flaska på 750 ml.", "kiliweb", "/images/products/off/7315121935883.jpg", true, false, "IKEA Vintersaga", 99m, "https://world.openfoodfacts.org/product/7315121935883", 72, 750 },
                    { 6033, 7.5m, "3416140120022", "Jaillance", 2, "Sparkling wine from Jaillance, made in France. 7.5% alcohol, 750 ml bottle.", "Mousserande vin från Jaillance, tillverkad i Frankrike. 7,5 % alkohol, flaska på 750 ml.", "sebleouf", "/images/products/off/3416140120022.jpg", true, false, "Jaillance Clairette de Die Tradition", 139m, "https://world.openfoodfacts.org/product/3416140120022", 136, 750 },
                    { 6034, 12.5m, "3296180005394", "La Vieille Ferme", 2, "Rosé wine from La Vieille Ferme, made in France. 12.5% alcohol, 750 ml bottle.", "Rosévin från La Vieille Ferme, tillverkad i Frankrike. 12,5 % alkohol, flaska på 750 ml.", "rac1975", "/images/products/off/3296180005394.jpg", true, false, "La Vieille Ferme Rosé", 109m, "https://world.openfoodfacts.org/product/3296180005394", 17, 750 },
                    { 6035, 11.0m, "3175520036338", "La Villageoise", 2, "White wine from La Villageoise. 11% alcohol, 250 ml bottle.", "Vitt vin från La Villageoise. 11 % alkohol, flaska på 250 ml.", "pth", "/images/products/off/3175520036338.jpg", true, false, "La Villageoise Dry White", 59m, "https://world.openfoodfacts.org/product/3175520036338", 73, 250 },
                    { 6036, 11.0m, "4304493263420", "Lidl", 2, "White wine from Lidl. 11% alcohol, 750 ml bottle.", "Vitt vin från Lidl. 11 % alkohol, flaska på 750 ml.", "hellodarkness", "/images/products/off/4304493263420.jpg", true, false, "Lidl Pinot Grigio delle Venezie", 129m, "https://world.openfoodfacts.org/product/4304493263420", 84, 750 },
                    { 6037, 12.5m, "3244081500005", "Listel", 2, "Rosé wine from Listel, made in France. 12.5% alcohol, 750 ml bottle.", "Rosévin från Listel, tillverkad i Frankrike. 12,5 % alkohol, flaska på 750 ml.", "jeanbono", "/images/products/off/3244081500005.jpg", true, false, "Listel", 99m, "https://world.openfoodfacts.org/product/3244081500005", 140, 750 },
                    { 6038, 11.0m, "5601012011500", "Mateus", 2, "Rosé wine from Mateus, made in Portugal. 11% alcohol, 750 ml bottle.", "Rosévin från Mateus, tillverkad i Portugal. 11 % alkohol, flaska på 750 ml.", "foodrepo", "/images/products/off/5601012011500.jpg", true, false, "Mateus Rosé Original", 99m, "https://world.openfoodfacts.org/product/5601012011500", 4, 750 },
                    { 6039, 12.5m, "3185370729960", "Moët & Chandon", 2, "Champagne from Moët & Chandon. 12.5% alcohol, 750 ml bottle.", "Champagne från Moët & Chandon. 12,5 % alkohol, flaska på 750 ml.", "prepperapp", "/images/products/off/3185370729960.jpg", true, true, "Moët & Chandon Impérial Brut", 349m, "https://world.openfoodfacts.org/product/3185370729960", 73, 750 },
                    { 6040, 12.0m, "3282946015837", "Nicolas Feuillatte", 2, "Champagne from Nicolas Feuillatte, made in France. 12% alcohol, 750 ml bottle.", "Champagne från Nicolas Feuillatte, tillverkad i Frankrike. 12 % alkohol, flaska på 750 ml.", "agamitsudo", "/images/products/off/3282946015837.jpg", true, false, "Nicolas Feuillatte", 289m, "https://world.openfoodfacts.org/product/3282946015837", 145, 750 },
                    { 6041, 18.0m, "3147699118368", "Porto Cruz", 2, "White port from Porto Cruz. 18% alcohol, 750 ml bottle.", "Vit portvin från Porto Cruz. 18 % alkohol, flaska på 750 ml.", "sebleouf", "/images/products/off/3147699118368.jpg", true, false, "Porto Cruz White Port", 89m, "https://world.openfoodfacts.org/product/3147699118368", 150, 750 },
                    { 6042, 13.5m, "84155993", "Torres", 2, "Red wine from Torres. 13.5% alcohol, 250 ml bottle.", "Rött vin från Torres. 13,5 % alkohol, flaska på 250 ml.", "flaeder", "/images/products/off/84155993.jpg", true, false, "Torres Coronas Tempranillo", 59m, "https://world.openfoodfacts.org/product/84155993", 127, 250 },
                    { 6043, 4.5m, "5937518666686", "Briska", 3, "Cider from Briska. 4.5% alcohol, 330 ml bottle.", "Cider från Briska. 4,5 % alkohol, flaska på 330 ml.", "smoothie-app", "/images/products/off/5937518666686.jpg", true, false, "Briska Fläder", 25m, "https://world.openfoodfacts.org/product/5937518666686", 89, 330 },
                    { 6044, 4.5m, "5411718910973", "Bulmers", 3, "Cider from Bulmers. 4.5% alcohol, 500 ml bottle. Ingredients: Apple juice (from concentrate), water, sugar, coloring: plain caramel, acid: malic acid, antioxidant: potassium metabisulphite.", "Cider från Bulmers. 4,5 % alkohol, flaska på 500 ml.", "prepperapp", "/images/products/off/5411718910973.jpg", true, false, "Bulmers Cider Original", 32m, "https://world.openfoodfacts.org/product/5411718910973", 76, 500 },
                    { 6045, 4.5m, "3560071246778", "Carrefour Bio", 3, "Cider from Carrefour Bio, made in France. 4.5% alcohol, 750 ml bottle.", "Cider från Carrefour Bio, tillverkad i Frankrike. 4,5 % alkohol, flaska på 750 ml.", "org-carrefour", "/images/products/off/3560071246778.jpg", true, false, "Carrefour Bio Organic Brut Cider", 43m, "https://world.openfoodfacts.org/product/3560071246778", 136, 750 },
                    { 6046, 4.5m, "5035766050100", "Inch's", 3, "Cider from Inch's, made in the United Kingdom. 4.5% alcohol, 440 ml can. Ingredients: Water, apple juice (from concentrate), sugar, acid: malic acid, antioxidant: sodium metabisulphite.", "Cider från Inch's, tillverkad i Storbritannien. 4,5 % alkohol, burk på 440 ml.", "raturina", "/images/products/off/5035766050100.jpg", true, false, "Inch's Medium Apple Cider", 24m, "https://world.openfoodfacts.org/product/5035766050100", 115, 440 },
                    { 6047, 7.0m, "7314720669557", "Kiviks Musteri", 3, "Cider from Kiviks Musteri. 7% alcohol, 275 ml bottle. Ingredients: Appelvin (SULFIT), appellmust, kolsyrat vatten.", "Cider från Kiviks Musteri. 7 % alkohol, flaska på 275 ml. Ingredienser: Äppelvin (SULFIT), äppelmust, kolsyrat vatten. Innehåller 79% äpple.", "panieravide", "/images/products/off/7314720669557.jpg", true, false, "Kiviks Musteri Skånsk Torr Äppelcider", 25m, "https://world.openfoodfacts.org/product/7314720669557", 111, 275 },
                    { 6048, 7.0m, "7314720183138", "Klassiker", 3, "Cider from Klassiker. 7% alcohol, 330 ml bottle. Ingredients: Päron - och äpplevin, kolsyrat vatten, Socker, arom, syra: E296, surhetsreglerande medel E331, konserveringsmedel: E202 och E220, fargämne E150b och E163.", "Cider från Klassiker. 7 % alkohol, flaska på 330 ml. Ingredienser: Päron - och äpplevin, kolsyrat vatten, socker, arom, syra: E296, surhetsreglerande medel E331, konserveringsmedel: E202 och E220.", "panieravide", "/images/products/off/7314720183138.jpg", true, false, "Klassiker Peach Cider", 28m, "https://world.openfoodfacts.org/product/7314720183138", 35, 330 },
                    { 6049, 4.5m, "7393714507020", "Kopparberg", 3, "Cider from Kopparberg, made in Sweden. 4.5% alcohol, 330 ml bottle.", "Cider från Kopparberg, tillverkad i Sverige. 4,5 % alkohol, flaska på 330 ml.", "thaialagata", "/images/products/off/7393714507020.jpg", true, false, "Kopparberg Strawberry & Lime", 22m, "https://world.openfoodfacts.org/product/7393714507020", 4, 330 },
                    { 6050, 7.0m, "7311100403008", "Rekorderlig", 3, "Cider from Rekorderlig. 7% alcohol, 500 ml bottle. Ingredients: Pear and apple wines, carbonated water, sugar, flavours, acid: citric acid, acidity regulator: sodium citrate, colours: caramel colouring, anthocyanins, preservatives: potassium sorbate, sulphur dioxide.", "Cider från Rekorderlig. 7 % alkohol, flaska på 500 ml. Ingredienser: Päron-och äpplevin, kolsyrat vatten, socker, aromämnen, syra: citronsyra, surhetsreglerande medel: natriumcitrat, färgämnen: sockerkulör, antocyanin, konserveringsmedel: kaliumsorbat, svaveldioxid.", "panieravide", "/images/products/off/7311100403008.jpg", true, false, "Rekorderlig Skogsbär", 44m, "https://world.openfoodfacts.org/product/7311100403008", 132, 500 },
                    { 6051, 4.5m, "3800069004448", "Somersby", 3, "Cider from Somersby. 4.5% alcohol, 330 ml bottle.", "Cider från Somersby. 4,5 % alkohol, flaska på 330 ml.", "hellodarkness", "/images/products/off/3800069004448.jpg", true, false, "Somersby Mango & Lime Cider", 29m, "https://world.openfoodfacts.org/product/3800069004448", 80, 330 },
                    { 6052, 2.5m, "3182280091828", "Écusson", 3, "Cider from Écusson, made in France. 2.5% alcohol, 750 ml bottle.", "Cider från Écusson, tillverkad i Frankrike. 2,5 % alkohol, flaska på 750 ml.", "kiliweb", "/images/products/off/3182280091828.jpg", true, false, "Écusson Organic Cider", 35m, "https://world.openfoodfacts.org/product/3182280091828", 120, 750 },
                    { 6053, 40.0m, "5700359304921", "Aalborg", 4, "Aquavit from Aalborg, made in Denmark. 40% alcohol, 1000 ml bottle.", "Akvavit från Aalborg, tillverkad i Danmark. 40 % alkohol, flaska på 1000 ml.", "ompopo", "/images/products/off/5700359304921.jpg", true, true, "Aalborg Jubileums Akevitt", 669m, "https://world.openfoodfacts.org/product/5700359304921", 133, 1000 },
                    { 6054, 40.0m, "7312040017683", "Absolut", 4, "Vodka from Absolut, made in Sweden. 40% alcohol, 700 ml bottle. Ingredients: Water, Swedish Vodka (grain distillate).", "Vodka från Absolut, tillverkad i Sverige. 40 % alkohol, flaska på 700 ml.", "prepperapp", "/images/products/off/7312040017683.jpg", true, false, "Absolut Vodka", 459m, "https://world.openfoodfacts.org/product/7312040017683", 137, 700 },
                    { 6055, 41.5m, "7048350000724", "Arcus", 4, "Aquavit from Arcus. 41.5% alcohol, 350 ml bottle.", "Akvavit från Arcus. 41,5 % alkohol, flaska på 350 ml.", "kiliweb", "/images/products/off/7048350000724.jpg", true, false, "Arcus Aquavit", 259m, "https://world.openfoodfacts.org/product/7048350000724", 105, 350 },
                    { 6056, 17.0m, "5011013100118", "Baileys", 4, "Liqueur from Baileys. 17% alcohol, 1000 ml bottle. Ingredients: Fresh Dairy Cream, Sugar, Alcohol, Maltodextrin, Milk Products, Cocoa extracts and flavours, Irish Whiskey, Colouring: 150b, Emulsifier: E471, Acidity regulator: E331.", "Likör från Baileys. 17 % alkohol, flaska på 1000 ml.", "prepperapp", "/images/products/off/5011013100118.jpg", true, false, "Baileys Original Irish Cream", 349m, "https://world.openfoodfacts.org/product/5011013100118", 82, 1000 },
                    { 6057, 40.0m, "5010106111956", "Ballantine's", 4, "Scotch whisky from Ballantine's. 40% alcohol, 1000 ml bottle.", "Skotsk whisky från Ballantine's. 40 % alkohol, flaska på 1000 ml.", "littlequeen", "/images/products/off/5010106111956.jpg", true, false, "Ballantine's Finest", 699m, "https://world.openfoodfacts.org/product/5010106111956", 125, 1000 },
                    { 6058, 40.0m, "3012990026301", "Bardinet", 4, "Rum from Bardinet. 40% alcohol, 1000 ml bottle. Ingredients: Rum.", "Rom från Bardinet. 40 % alkohol, flaska på 1000 ml.", "teolemon", "/images/products/off/3012990026301.jpg", true, false, "Bardinet Rhum Negrita", 469m, "https://world.openfoodfacts.org/product/3012990026301", 37, 1000 },
                    { 6059, 40.0m, "5010677714006", "Bombay Sapphire", 4, "Gin from Bombay Sapphire. 40% alcohol, 700 ml bottle. Ingredients: Almonds from spain, angelica (root) from saxony, lemon peel from spain, coriander (seeds) from morocco, liquorice from china, cassia bark from indo-china, juniper berries from italy, cubeb berries from java, orris (iris root) from italy, grains of paradise from west africa.", "Gin från Bombay Sapphire. 40 % alkohol, flaska på 700 ml.", "openfoodfacts-contributors", "/images/products/off/5010677714006.jpg", true, false, "Bombay Sapphire London Dry Gin", 429m, "https://world.openfoodfacts.org/product/5010677714006", 79, 700 },
                    { 6060, 35.0m, "5000281031033", "Captain Morgan", 4, "Rum from Captain Morgan. 35% alcohol, 700 ml bottle.", "Rom från Captain Morgan. 35 % alkohol, flaska på 700 ml.", "teolemon", "/images/products/off/5000281031033.jpg", true, false, "Captain Morgan Spiced Gold", 349m, "https://world.openfoodfacts.org/product/5000281031033", 51, 700 },
                    { 6061, 40.0m, "4809015157480", "Don Papa", 4, "Rum from Don Papa. 40% alcohol, 700 ml bottle.", "Rom från Don Papa. 40 % alkohol, flaska på 700 ml.", "prepperapp", "/images/products/off/4809015157480.jpg", true, false, "Don Papa Baroko Rum", 389m, "https://world.openfoodfacts.org/product/4809015157480", 37, 700 },
                    { 6062, 37.5m, "5000289925440", "Gordon's", 4, "Gin from Gordon's. 37.5% alcohol, 700 ml bottle.", "Gin från Gordon's. 37,5 % alkohol, flaska på 700 ml.", "prepperapp", "/images/products/off/5000289925440.jpg", true, false, "Gordon's London Dry Gin", 379m, "https://world.openfoodfacts.org/product/5000289925440", 138, 700 },
                    { 6063, 35.0m, "5099873001370", "Jack Daniel's", 4, "Whisky from Jack Daniel's. 35% alcohol, 700 ml bottle. Ingredients: Whiskey, liqueur, honey.", "Whisky från Jack Daniel's. 35 % alkohol, flaska på 700 ml.", "foodless", "/images/products/off/5099873001370.jpg", true, false, "Jack Daniel's Original Recipe Tennessee Honey", 419m, "https://world.openfoodfacts.org/product/5099873001370", 85, 700 },
                    { 6064, 40.0m, "5099873089798", "Jack Daniel's", 4, "Whisky from Jack Daniel's. 40% alcohol, 700 ml bottle.", "Whisky från Jack Daniel's. 40 % alkohol, flaska på 700 ml.", "spajzy", "/images/products/off/5099873089798.jpg", true, false, "Jack Daniel's Whiskey", 329m, "https://world.openfoodfacts.org/product/5099873089798", 149, 700 },
                    { 6065, 40.0m, "3099873045864", "Jack Daniel's", 4, "Whisky from Jack Daniel's. 40% alcohol, 700 ml bottle. Ingredients: Tennessee whiskey.", "Whisky från Jack Daniel's. 40 % alkohol, flaska på 700 ml.", "jbieber", "/images/products/off/3099873045864.jpg", true, false, "Jack Daniel's Whisky Old N°7", 419m, "https://world.openfoodfacts.org/product/3099873045864", 83, 700 },
                    { 6066, 40.0m, "5000267014203", "Johnnie Walker", 4, "Scotch whisky from Johnnie Walker, made in the United Kingdom. 40% alcohol, 700 ml bottle.", "Skotsk whisky från Johnnie Walker, tillverkad i Storbritannien. 40 % alkohol, flaska på 700 ml.", "maugb89", "/images/products/off/5000267014203.jpg", true, false, "Johnnie Walker Red Scotch whisky", 469m, "https://world.openfoodfacts.org/product/5000267014203", 38, 700 },
                    { 6067, 40.0m, "5010327105215", "Monkey Shoulder", 4, "Scotch whisky from Monkey Shoulder, made in the United Kingdom. 40% alcohol, 700 ml bottle.", "Skotsk whisky från Monkey Shoulder, tillverkad i Storbritannien. 40 % alkohol, flaska på 700 ml.", "openfoodfacts-contributors", "/images/products/off/5010327105215.jpg", true, false, "Monkey Shoulder", 449m, "https://world.openfoodfacts.org/product/5010327105215", 31, 700 },
                    { 6068, 37.5m, "3147690061007", "Poliakov", 4, "Vodka from Poliakov. 37.5% alcohol, 700 ml bottle. Ingredients: Vodka.", "Vodka från Poliakov. 37,5 % alkohol, flaska på 700 ml.", "miles67off", "/images/products/off/3147690061007.jpg", true, false, "Poliakov", 419m, "https://world.openfoodfacts.org/product/3147690061007", 85, 700 },
                    { 6069, 40.0m, "3250510102115", "Prince Hubert de Polignac", 4, "Cognac from Prince Hubert de Polignac. 40% alcohol, 700 ml bottle.", "Konjak från Prince Hubert de Polignac. 40 % alkohol, flaska på 700 ml.", "openfoodfacts-contributors", "/images/products/off/3250510102115.jpg", true, false, "Prince Hubert de Polignac Cognac VS", 749m, "https://world.openfoodfacts.org/product/3250510102115", 101, 700 },
                    { 6070, 40.0m, "3024482270109", "Rémy Martin", 4, "Cognac from Rémy Martin. 40% alcohol, 700 ml bottle.", "Konjak från Rémy Martin. 40 % alkohol, flaska på 700 ml.", "kiliweb", "/images/products/off/3024482270109.jpg", true, false, "Rémy Martin VSOP Fine Champagne Cognac", 679m, "https://world.openfoodfacts.org/product/3024482270109", 124, 700 },
                    { 6071, 37.5m, "5410316442930", "Smirnoff", 4, "Vodka from Smirnoff. 37.5% alcohol, 1000 ml bottle.", "Vodka från Smirnoff. 37,5 % alkohol, flaska på 1000 ml.", "prepperapp", "/images/products/off/5410316442930.jpg", true, false, "Smirnoff Vodka", 539m, "https://world.openfoodfacts.org/product/5410316442930", 146, 1000 },
                    { 6072, 15.0m, "3047100055421", "Pernod", 4, "Liqueur from Pernod. 15% alcohol, 1000 ml bottle.", "Likör från Pernod. 15 % alkohol, flaska på 1000 ml.", "littlequeen", "/images/products/off/3047100055421.jpg", true, false, "Suze", 309m, "https://world.openfoodfacts.org/product/3047100055421", 93, 1000 },
                    { 6073, 43.1m, "5000281015248", "Tanqueray", 4, "Gin from Tanqueray, made in the United Kingdom. 43.1% alcohol, 700 ml bottle. Ingredients: Gin.", "Gin från Tanqueray, tillverkad i Storbritannien. 43,1 % alkohol, flaska på 700 ml.", "tenlight", "/images/products/off/5000281015248.jpg", true, false, "Tanqueray Gin", 379m, "https://world.openfoodfacts.org/product/5000281015248", 52, 700 },
                    { 6074, 0.0m, "8008440214065", "Birra Peroni", 5, "Alcohol-free beer from Birra Peroni, made in Italy. Alcohol-free, 330 ml bottle. Ingredients: Water, barley malt, maize, hops, natural flavours.", "Alkoholfri öl från Birra Peroni, tillverkad i Italien. Alkoholfri, flaska på 330 ml. Ingredienser: Vand, bygmalt, italiensk majs gryn, humle, naturlige smaker.", "municorn-calorie-counter-app", "/images/products/off/8008440214065.jpg", true, false, "Birra Peroni Non-Alcoholic", 16m, "https://world.openfoodfacts.org/product/8008440214065", 136, 330 },
                    { 6075, 0.5m, "3148592010650", "Bonne Nouvelle", 5, "Rosé wine from Bonne Nouvelle. Alcohol-free, 750 ml bottle.", "Rosévin från Bonne Nouvelle. Alkoholfri, flaska på 750 ml.", "kiliweb", "/images/products/off/3148592010650.jpg", true, false, "Bonne Nouvelle Rosé", 69m, "https://world.openfoodfacts.org/product/3148592010650", 141, 750 },
                    { 6076, 0.0m, "7310401034799", "Brutal Brewing", 5, "Alcohol-free beer from Brutal Brewing. Alcohol-free, 330 ml bottle. Ingredients: Water, barley malt and hops.", "Alkoholfri öl från Brutal Brewing. Alkoholfri, flaska på 330 ml.", "kiliweb", "/images/products/off/7310401034799.jpg", true, false, "Brutal Brewing A Ship Full of IPA", 15m, "https://world.openfoodfacts.org/product/7310401034799", 131, 330 },
                    { 6077, 0.5m, "7310070007476", "Carlsberg", 5, "Alcohol-free beer from Carlsberg. Alcohol-free, 330 ml bottle.", "Alkoholfri öl från Carlsberg. Alkoholfri, flaska på 330 ml. Ingredienser: Vatten, kornmalt sologiskt producerat. carlsberg sverige konsumentservice: er, humle naturlig humlearom, kornmaltextrakt 20 mer om innehållet: näringsväi lsbergsverige se brycct.", "macrofactor", "/images/products/off/7310070007476.jpg", true, false, "Carlsberg Alcohol Free Organic Pilsner", 18m, "https://world.openfoodfacts.org/product/7310070007476", 146, 330 },
                    { 6078, 0.0m, "7310070006011", "Carlsberg", 5, "Alcohol-free beer from Carlsberg. Alcohol-free, 330 ml bottle.", "Alkoholfri öl från Carlsberg. Alkoholfri, flaska på 330 ml. Ingredienser: Vatten, kornmalt, humle, naturliga aromer, humleolja.", "watermelonapplepie", "/images/products/off/7310070006011.jpg", true, false, "Carlsberg Hoppy Lager (alcohol free)", 18m, "https://world.openfoodfacts.org/product/7310070006011", 116, 330 },
                    { 6079, 0.0m, "40534695", "Clausthaler", 5, "Alcohol-free beer from Clausthaler. Alcohol-free, 330 ml bottle.", "Alkoholfri öl från Clausthaler. Alkoholfri, flaska på 330 ml.", "aquilax", "/images/products/off/40534695.jpg", true, false, "Clausthaler Classic Premium Non-Alcoholic", 13m, "https://world.openfoodfacts.org/product/40534695", 40, 330 },
                    { 6080, 0.0m, "5410228291879", "Corona", 5, "Alcohol-free beer from Corona. Alcohol-free, 330 ml bottle.", "Alkoholfri öl från Corona. Alkoholfri, flaska på 330 ml.", "municorn-calorie-counter-app", "/images/products/off/5410228291879.jpg", true, false, "Corona Cero", 20m, "https://world.openfoodfacts.org/product/5410228291879", 42, 330 },
                    { 6081, 0.0m, "8410036808914", "Freixenet", 5, "Alcohol-free wine from Freixenet. Alcohol-free, 750 ml bottle.", "Alkoholfritt vin från Freixenet. Alkoholfri, flaska på 750 ml.", "kiliweb", "/images/products/off/8410036808914.jpg", true, false, "Freixenet Sans Alcool Selected Sparkling", 99m, "https://world.openfoodfacts.org/product/8410036808914", 4, 750 },
                    { 6082, 0.0m, "3500610146886", "JP Chenet", 5, "Alcohol-free wine from JP Chenet, made in France. Alcohol-free, 750 ml bottle. Ingredients: Grapes,Concentrated Grape Must / Rectified Concentrated Must,SULFITES,Tartaric acid,rectified concentrated grape must,preservatives (potassium sorbate,SULPHITES,dimethyl dicarbonate).", "Alkoholfritt vin från JP Chenet, tillverkad i Frankrike. Alkoholfri, flaska på 750 ml.", "kiliweb", "/images/products/off/3500610146886.jpg", true, false, "JP Chenet Cabernet-Syrah", 89m, "https://world.openfoodfacts.org/product/3500610146886", 123, 750 },
                    { 6083, 0.0m, "5708636220391", "Naturfrisk", 5, "Ginger beer from Naturfrisk. Alcohol-free, 275 ml bottle.", "Ginger beer från Naturfrisk. Alkoholfri, flaska på 275 ml. Ingredienser: Vatten, socker.", "municorn-calorie-counter-app", "/images/products/off/5708636220391.jpg", true, false, "Naturfrisk Ginger Beer Bio", 13m, "https://world.openfoodfacts.org/product/5708636220391", 145, 275 },
                    { 6084, 0.0m, "3124480186850", "Schweppes", 5, "Tonic water from Schweppes. Alcohol-free, 330 ml can. Ingredients: Carbonated water, sugar, acidifier: citric acid, natural aromas, aroma: quinine, sweeteners: acesulfame k and sucralose.", "Tonic från Schweppes. Alkoholfri, burk på 330 ml.", "foodless", "/images/products/off/3124480186850.jpg", true, false, "Schweppes Indian Tonic", 14m, "https://world.openfoodfacts.org/product/3124480186850", 51, 330 },
                    { 6085, 0.0m, "5449000280206", "Schweppes", 5, "Tonic water from Schweppes. Alcohol-free, 900 ml bottle.", "Tonic från Schweppes. Alkoholfri, flaska på 900 ml.", "foodiq", "/images/products/off/5449000280206.jpg", true, false, "Schweppes Tonic Water", 42m, "https://world.openfoodfacts.org/product/5449000280206", 36, 900 },
                    { 6086, 0.0m, "5010134916431", "Stone's", 5, "Ginger beer from Stone's. Alcohol-free, 330 ml bottle.", "Ginger beer från Stone's. Alkoholfri, flaska på 330 ml. Ingredienser: Kolsyrat vatten, socker, syra (E330), smakämnen, ingefärsextrakt, färgämne (E150d)(sulfiter), konserveringsmedel (E202, E211, E242), skumbildande medel.", "sebleouf", "/images/products/off/5010134916431.jpg", true, false, "Stone's Ginger Joe", 14m, "https://world.openfoodfacts.org/product/5010134916431", 147, 330 }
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
