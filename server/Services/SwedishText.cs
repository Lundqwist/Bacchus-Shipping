namespace BacchusShipping.Services
{
    /// <summary>
    /// Swedish for every message the API sends, keyed by the English text used in the code (see <see cref="Text"/>).
    /// Keep the {0} placeholders. A message missing here is sent in English.
    /// </summary>
    /// <remarks>
    /// A dictionary is a lookup table: you give it a key (here the English text) and get the value (the Swedish text).
    /// Each line below is written as <c>["English"] = "Swedish"</c>.
    /// </remarks>
    public static class SwedishText
    {
        public static readonly IReadOnlyDictionary<string, string> Messages = new Dictionary<string, string>
        {
            // Accounts
            ["Your form couldn't be sent. Please wait a moment and try again."] = "Formuläret kunde inte skickas. Vänta en stund och försök igen.",
            ["Please accept the terms and the privacy policy."] = "Godkänn villkoren och integritetspolicyn.",
            ["That username is already taken."] = "Användarnamnet är redan upptaget.",
            ["There is already an account with that email address."] = "Det finns redan ett konto med den e-postadressen.",
            ["Wrong username or password."] = "Fel användarnamn eller lösenord.",
            ["Another account already uses that email address."] = "Ett annat konto använder redan den e-postadressen.",
            ["Date of birth can't be in the future."] = "Födelsedatumet kan inte ligga i framtiden.",
            ["Please check your date of birth."] = "Kontrollera ditt födelsedatum.",
            ["You must be at least {0} years old to shop with us."] = "Du måste ha fyllt {0} år för att handla hos oss.",
            ["User not found."] = "Användaren hittades inte.",
            ["You can't remove your own admin role."] = "Du kan inte ta bort din egen administratörsroll.",
            ["You can't deactivate your own account."] = "Du kan inte inaktivera ditt eget konto.",

            // Demo accounts (login page, Development only)
            ["Manages users, orders, campaigns and delivery zones"] = "Sköter användare, beställningar, kampanjer och leveranszoner",
            ["Shop staff: products, stock, preparing orders"] = "Butikspersonal: produkter, lager, förbereder beställningar",
            ["Delivers orders and checks ID at the door"] = "Levererar beställningar och kontrollerar legitimation vid dörren",
            ["Shops for drinks (has a Stockholm address)"] = "Handlar drycker (har en adress i Stockholm)",

            // Catalogue, campaigns and zones
            ["Product not found."] = "Produkten hittades inte.",
            ["Pick a category."] = "Välj en kategori.",
            ["Stock changed because of a new order. Reload and try again."] = "Lagret ändrades på grund av en ny beställning. Ladda om och försök igen.",
            ["This product is in earlier orders, so it was hidden instead of deleted."] = "Produkten finns i tidigare beställningar, så den doldes i stället för att tas bort.",
            ["Campaign not found."] = "Kampanjen hittades inte.",
            ["The campaign must end after it starts."] = "Kampanjen måste sluta efter att den börjar.",
            ["Sorry, we don't deliver to that postal code yet."] = "Tyvärr levererar vi inte till det postnumret än.",
            ["Zone not found."] = "Zonen hittades inte.",
            ["Customers have addresses in this zone, so it can't be deleted. Change its fee or minimum instead."] =
                "Kunder har adresser i den här zonen, så den kan inte tas bort. Ändra avgiften eller minsta ordervärdet i stället.",

            // Cart and addresses
            ["{0} is out of stock."] = "{0} är slut i lager.",
            ["Only {0} of {1} in stock."] = "Bara {0} st. {1} i lager.",
            ["Only {0} of {1} left."] = "Bara {0} st. {1} kvar.",
            ["That item is no longer in your cart."] = "Varan finns inte längre i din varukorg.",
            ["Address not found."] = "Adressen hittades inte.",
            ["You can save up to 10 addresses."] = "Du kan spara upp till 10 adresser.",
            ["This address is used by an earlier order, so it is kept for the order history."] =
                "Adressen används av en tidigare beställning, så den sparas för beställningshistoriken.",

            // Checkout and orders
            ["Your order couldn't be sent. Please wait a moment and try again."] = "Beställningen kunde inte skickas. Vänta en stund och försök igen.",
            ["Your cart is empty."] = "Din varukorg är tom.",
            ["The minimum order for {0} is {1:0} kr before discounts."] = "Minsta ordervärde för {0} är {1:0} kr före rabatter.",
            ["Please confirm that you are of legal age and will show ID on delivery."] =
                "Bekräfta att du har uppnått åldersgränsen och kommer att visa legitimation vid leveransen.",
            ["You must be at least {0} years old to order."] = "Du måste ha fyllt {0} år för att beställa.",
            ["That delivery time isn't available any more. Please pick another."] = "Den leveranstiden finns inte längre. Välj en annan.",
            ["Stock changed while you were checking out. Please review your cart and try again."] =
                "Lagret ändrades medan du var i kassan. Gå igenom din varukorg och försök igen.",
            ["Order not found."] = "Beställningen hittades inte.",
            ["The shop has already started on this order, so it can't be cancelled here."] =
                "Butiken har redan börjat med beställningen, så den kan inte avbrytas här.",

            // Staff, drivers and admin
            ["Only placed orders can be prepared (this one is {0})."] = "Bara lagda beställningar kan förberedas (den här är {0}).",
            ["placed"] = "lagd",
            ["preparing"] = "under förberedelse",
            ["out for delivery"] = "ute för leverans",
            ["delivered"] = "levererad",
            ["cancelled"] = "avbruten",
            ["Prepare the order before handing it to a driver."] = "Förbered beställningen innan du lämnar den till en chaufför.",
            ["Pick a user with the Driver role."] = "Välj en användare med rollen Chaufför.",
            ["The driver has already picked this order up."] = "Chauffören har redan hämtat beställningen.",
            ["Delivery not found."] = "Leveransen hittades inte.",
            ["This delivery has already been picked up."] = "Leveransen har redan hämtats.",
            ["Pick the order up before marking it delivered."] = "Hämta beställningen innan du markerar den som levererad.",
            ["Check the customer's ID before handing over the order. If you can't, refuse the delivery."] =
                "Kontrollera kundens legitimation innan du lämnar över beställningen. Om det inte går, neka leveransen.",
            ["This delivery is already finished."] = "Leveransen är redan avslutad.",
            ["A cancelled order can't be reopened; its stock has been returned."] = "En avbruten beställning kan inte öppnas igen; varorna har gått tillbaka till lagret.",

            // Validation attributes (Models/Requests.cs)
            ["Username must be 3–50 characters."] = "Användarnamnet måste vara 3–50 tecken.",
            ["Username may only contain letters, digits, '_', '.' and '-'."] = "Användarnamnet får bara innehålla bokstäver, siffror, '_', '.' och '-'.",
            ["Enter a valid email address."] = "Ange en giltig e-postadress.",
            ["Password must be at least 8 characters."] = "Lösenordet måste vara minst 8 tecken.",
            ["Date of birth is required."] = "Födelsedatum måste anges.",
            ["Enter a valid phone number."] = "Ange ett giltigt telefonnummer.",
            ["Street is required."] = "Gatuadress måste anges.",
            ["Postal code is required."] = "Postnummer måste anges.",
            ["Postal code must be 5 digits, like 114 35."] = "Postnumret måste vara 5 siffror, till exempel 114 35.",
            ["City is required."] = "Ort måste anges.",
            ["Image must be a site path (/images/...) or an https address."] = "Bilden måste vara en sökväg på webbplatsen (/images/...) eller en https-adress.",
            ["Discount must be between 0.5 and 90 percent."] = "Rabatten måste vara mellan 0,5 och 90 procent.",
            ["Prefix must be 1–5 digits."] = "Början av postnumret måste vara 1–5 siffror.",
            ["Say why the delivery was refused."] = "Skriv varför leveransen nekades.",
            ["Role must be Customer, Distributor, Driver or Admin."] = "Rollen måste vara Customer, Distributor, Driver eller Admin.",

            // Infrastructure
            ["Too many attempts. Please wait a minute and try again."] = "För många försök. Vänta en minut och försök igen.",
            ["Something went wrong on our side."] = "Något gick fel hos oss.",
            ["No such API endpoint."] = "Den API-adressen finns inte.",
        };
    }
}
