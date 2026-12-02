// EF Core MIGRATION, generated with "dotnet ef migrations add <Name>" (don't edit it by hand).
// A migration is one step of changes to the database: Up() makes the change (create tables,
// add columns, insert seed data), Down() undoes it. Program.cs applies all migrations at start-up
// in Development, so the database always matches the C# classes in the Models folder.
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BacchusShipping.Migrations
{
    /// <inheritdoc />
    public partial class SwedishTexts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DescriptionSv",
                table: "Products",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NameSv",
                table: "DeliveryZones",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NameSv",
                table: "Categories",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DescriptionSv",
                table: "Campaigns",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NameSv",
                table: "Campaigns",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Campaigns",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "DescriptionSv", "NameSv" },
                values: new object[] { "5 % rabatt på allt under skördemånaden.", "Höstskörd" });

            migrationBuilder.UpdateData(
                table: "Campaigns",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "DescriptionSv", "NameSv" },
                values: new object[] { "10 % rabatt på hela beställningen, ända fram till julafton.", "Julglädje" });

            migrationBuilder.UpdateData(
                table: "Campaigns",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "DescriptionSv", "NameSv" },
                values: new object[] { "15 % rabatt när vi ringer in det nya året.", "Nyårsbubbel" });

            migrationBuilder.UpdateData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: 1,
                column: "NameSv",
                value: "Öl");

            migrationBuilder.UpdateData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: 2,
                column: "NameSv",
                value: "Vin");

            migrationBuilder.UpdateData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: 3,
                column: "NameSv",
                value: "Cider");

            migrationBuilder.UpdateData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: 4,
                column: "NameSv",
                value: "Sprit");

            migrationBuilder.UpdateData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: 5,
                column: "NameSv",
                value: "Alkoholfritt");

            migrationBuilder.UpdateData(
                table: "DeliveryZones",
                keyColumn: "Id",
                keyValue: 1,
                column: "NameSv",
                value: "Stockholms innerstad");

            migrationBuilder.UpdateData(
                table: "DeliveryZones",
                keyColumn: "Id",
                keyValue: 2,
                column: "NameSv",
                value: "Stockholm söder");

            migrationBuilder.UpdateData(
                table: "DeliveryZones",
                keyColumn: "Id",
                keyValue: 3,
                column: "NameSv",
                value: "Solna och Sundbyberg");

            migrationBuilder.UpdateData(
                table: "DeliveryZones",
                keyColumn: "Id",
                keyValue: 4,
                column: "NameSv",
                value: "Uppsala");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 1001,
                column: "DescriptionSv",
                value: "En klar och humlig pale ale med toner av citrus och kexig malt. Bryggd för långa kvällar vid brasan.");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 1002,
                column: "DescriptionSv",
                value: "Mörk och mjuk, med rostat kaffe, kakao och en aning rök.");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 1003,
                column: "DescriptionSv",
                value: "En värmande säsongsöl kryddad med kanel, apelsinskal och en touch av honung.");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 1004,
                column: "DescriptionSv",
                value: "Frisk, ren och läskande. Vardagslagern för alla tillfällen.");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 1005,
                column: "DescriptionSv",
                value: "Grumlig och mjuk, med banan och nejlika från den traditionella jästen.");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 1006,
                column: "DescriptionSv",
                value: "En disig IPA full av tropisk frukt och en mild beska.");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 2001,
                column: "DescriptionSv",
                value: "En klassisk röd blend av Merlot och Cabernet med svarta vinbär, ceder och mjuka tanniner. Passar till rostbiff och hårdost.");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 2002,
                column: "DescriptionSv",
                value: "Halvtorrt vitt vin med grönt äpple, lime och en lång mineralisk eftersmak. Passar till kryddstark mat och fisk.");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 2003,
                column: "DescriptionSv",
                value: "Lätta, friska bubblor med päron och vita blommor. Gjord för att skåla i.");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 2004,
                column: "DescriptionSv",
                value: "Ekfatslagrad Tempranillo med mogna körsbär, vanilj och läder. Passar till lamm.");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 2005,
                column: "DescriptionSv",
                value: "Ljus och torr, med jordgubbe och en antydan av örter. Passar till sallader och skaldjur.");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 2006,
                column: "DescriptionSv",
                value: "Rött vinglögg med kardemumma, nejlika och kanel. Serveras varm med mandel och russin.");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 3001,
                column: "DescriptionSv",
                value: "Pressad av krispiga, senskördade äpplen. Torr, syrlig och läskande.");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 3002,
                column: "DescriptionSv",
                value: "Saftigt päron lyft av blommig fläder. Godast iskall.");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 3003,
                column: "DescriptionSv",
                value: "Äppelcider med björnbär och hallon. Söt, fruktig och rosa.");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 4001,
                column: "DescriptionSv",
                value: "Tolv år på ekfat ger honung, torkad frukt och en viskning av torvrök.");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 4002,
                column: "DescriptionSv",
                value: "Tydlig enbärston med citronskal och koriander. Perfekt med tonic.");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 4003,
                column: "DescriptionSv",
                value: "Destillerad fem gånger av vintervete för en ren och silkeslen avslutning.");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 4004,
                column: "DescriptionSv",
                value: "Fyllig melass, kola och kryddor från karibiska fat.");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 4005,
                column: "DescriptionSv",
                value: "Kummin och dill med en festlig touch av apelsin. Ett måste på julbordet.");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 4006,
                column: "DescriptionSv",
                value: "Len och mjuk, med aprikos, vanilj och rostad ek.");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 5001,
                column: "DescriptionSv",
                value: "All den humliga smaken från vår pale ale, utan alkohol.");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 5002,
                column: "DescriptionSv",
                value: "En mörk och maltig julmust med humle och kryddor.");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 5003,
                column: "DescriptionSv",
                value: "Frisk tonic med kinin, gjord för gin.");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 5004,
                column: "DescriptionSv",
                value: "Het ingefära med lime. Blanda med rom eller drick den som den är.");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 5005,
                column: "DescriptionSv",
                value: "Avalkoholiserat mousserande vin med grönt äpple och citrus.");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DescriptionSv",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "NameSv",
                table: "DeliveryZones");

            migrationBuilder.DropColumn(
                name: "NameSv",
                table: "Categories");

            migrationBuilder.DropColumn(
                name: "DescriptionSv",
                table: "Campaigns");

            migrationBuilder.DropColumn(
                name: "NameSv",
                table: "Campaigns");
        }
    }
}
