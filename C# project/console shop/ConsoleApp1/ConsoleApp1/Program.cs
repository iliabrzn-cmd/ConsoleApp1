using System.Linq;
using System.Security.Cryptography;
using ConsoleApp1.Models;
using Spectre.Console;

StoreDataManager dataManager = new StoreDataManager();
StoreService store = new StoreService(dataManager);
store.MessageHandler = message => AnsiConsole.MarkupLine(Markup.Escape(message));
await AnsiConsole.Status()
    .StartAsync("Loading store data...", async _ => await store.InitializeAsync());

User? currentUser = null;
ShoppingCart cart = new ShoppingCart();
UiStatus uiStatus = new UiStatus();
bool applicationIsRunning = true;

while (applicationIsRunning)
{
    AnsiConsole.Clear();
    ShowStatusNotification(uiStatus);
    AnsiConsole.Write(new Rule("[cyan]Gaming Console Store[/]").RuleStyle("cyan"));

    if (currentUser == null)
    {
        AnsiConsole.Write(new Panel("Browse, purchase, and manage gaming consoles.")
            .Header("Welcome")
            .Border(BoxBorder.Rounded));
        string[] authOptions = { "Log In", "Register" };
        string authChoice = AnsiConsole.Prompt(new SelectionPrompt<string>()
            .Title("Choose an option")
            .PageSize(5)
            .AddChoices(authOptions));

        if (authChoice == "Log In")
        {
            currentUser = await LoginUserAsync(store, uiStatus);
        }
        else
        {
            currentUser = await RegisterUserAsync(store, uiStatus);
        }
    }
    else
    {
        AnsiConsole.Write(new Panel(
                $"[bold]{Markup.Escape(currentUser.FirstName)} {Markup.Escape(currentUser.LastName)}[/]  |  Role: [yellow]{Markup.Escape(currentUser.Status.ToString())}[/]")
            .Header("Current user")
            .Border(BoxBorder.Rounded));
        List<string> mainOptions = new List<string>
        {
            "Shop",
            "Check active installments"
        };
        if (currentUser.Status != UserStatus.Admin && currentUser.Status != UserStatus.Staff)
        {
            mainOptions.Add("Submit CV");
        }
        if (currentUser.Status == UserStatus.Admin)
        {
            mainOptions.Add("Admin console");
        }
        mainOptions.Add("Log Out");

        string mainChoice = AnsiConsole.Prompt(new SelectionPrompt<string>()
            .Title("Main Menu")
            .AddChoices(mainOptions));
        if (mainChoice == "Log Out")
        {
            if (AnsiConsole.Prompt(new ConfirmationPrompt("Log out and clear your cart?")))
            {
                cart.Clear();
                currentUser = null;
            }
        }
        else if (mainChoice == "Check active installments")
        {
            await ShowInstallmentsAsync(store, currentUser);
        }
        else if (mainChoice == "Submit CV")
        {
            await SubmitCvFromMenuAsync(store, currentUser);
        }
        else if (mainChoice == "Admin console" && currentUser.Status == UserStatus.Admin)
        {
            await AdminConsoleAsync(store, currentUser);
        }
        else if (mainChoice == "Shop")
        {
            await RunStoreSessionAsync(store, currentUser, cart, uiStatus);
        }
    }
}

AnsiConsole.Clear();
ShowStatusNotification(uiStatus);
AnsiConsole.Write(new Rule("[green]Thank you for visiting the store[/]").RuleStyle("green"));

static async Task<User?> RegisterUserAsync(StoreService store, UiStatus uiStatus)
{
    AnsiConsole.Clear();
    ShowStatusNotification(uiStatus);
    AnsiConsole.Write(new Rule("[cyan]Register[/]").RuleStyle("cyan"));

    string firstName = RequiredText("First name");
    string lastName = RequiredText("Last name");
    UserStatus[] userStatuses = Enum.GetValues<UserStatus>();
    List<string> statusOptions = userStatuses.Select(status => status.ToString()).ToList();
    statusOptions.Add("Previous");
    string statusChoice = AnsiConsole.Prompt(new SelectionPrompt<string>()
        .Title("Choose your role")
        .AddChoices(statusOptions));
    if (statusChoice == "Previous")
    {
        return null;
    }

    UserStatus selectedStatus = Enum.Parse<UserStatus>(statusChoice);
    string userEmail = AnsiConsole.Prompt(new TextPrompt<string>("Email (must end with @gmail.com)")
        .Validate(email => email.EndsWith("@gmail.com", StringComparison.OrdinalIgnoreCase)
            ? ValidationResult.Success()
            : ValidationResult.Error("[red]Email must end with @gmail.com.[/]")));
    string password = AnsiConsole.Prompt(new TextPrompt<string>("Create a password")
        .Secret()
        .Validate(value => string.IsNullOrWhiteSpace(value)
            ? ValidationResult.Error("[red]Password is required.[/]")
            : ValidationResult.Success()));

    return await store.RegisterUserAsync(
        firstName,
        lastName,
        selectedStatus,
        userEmail,
        password);
}

static async Task<User?> LoginUserAsync(StoreService store, UiStatus uiStatus)
{
    AnsiConsole.Clear();
    ShowStatusNotification(uiStatus);
    string loginStart = AnsiConsole.Prompt(new SelectionPrompt<string>()
        .Title("Log In")
        .AddChoices("Continue", "Previous"));
    if (loginStart == "Previous")
    {
        return null;
    }

    AnsiConsole.Clear();
    ShowStatusNotification(uiStatus);
    AnsiConsole.Write(new Rule("[cyan]Log In[/]").RuleStyle("cyan"));
    string email = AnsiConsole.Prompt(new TextPrompt<string>("Email")
        .Validate(value => string.IsNullOrWhiteSpace(value)
            ? ValidationResult.Error("[red]Email is required.[/]")
            : ValidationResult.Success()));
    string password = AnsiConsole.Prompt(new TextPrompt<string>("Password").Secret()
        .Validate(value => string.IsNullOrWhiteSpace(value)
            ? ValidationResult.Error("[red]Password is required.[/]")
            : ValidationResult.Success()));

    User? user = store.Users.FirstOrDefault(candidate =>
        string.Equals(candidate.Email, email, StringComparison.OrdinalIgnoreCase));
    if (user == null || !PasswordMatches(user, password))
    {
        AnsiConsole.MarkupLine("[red]Email or password is incorrect.[/]");
        return null;
    }

    await store.RecordSuccessfulLoginAsync(user);
    return user;
}

static bool PasswordMatches(User user, string password)
{
    byte[] salt = Convert.FromBase64String(user.PasswordSalt);
    byte[] expectedHash = Convert.FromBase64String(user.PasswordHash);
    byte[] actualHash = Rfc2898DeriveBytes.Pbkdf2(
        password,
        salt,
        100000,
        HashAlgorithmName.SHA256,
        expectedHash.Length);
    return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
}

static async Task RunStoreSessionAsync(StoreService store, User user, ShoppingCart cart, UiStatus uiStatus)
{
    bool sessionIsRunning = true;
    while (sessionIsRunning)
    {
        AnsiConsole.Clear();
        ShowStatusNotification(uiStatus);
        AnsiConsole.Write(new Panel(
                $"[bold]{Markup.Escape(user.FirstName)} {Markup.Escape(user.LastName)}[/]  |  Role: [yellow]{Markup.Escape(user.Status.ToString())}[/]")
            .Header("Store")
            .Border(BoxBorder.Rounded));
        string[] options = user.Status == UserStatus.Admin
            ? new[] { "Browse consoles", "View cart", "Checkout", "Add console stock", "Previous" }
            : new[] { "Browse consoles", "View cart", "Checkout", "Previous" };
        string choice = AnsiConsole.Prompt(new SelectionPrompt<string>()
            .Title("Store Menu")
            .PageSize(8)
            .AddChoices(options));

        switch (choice)
        {
            case "Browse consoles":
                await BrowseConsolesAsync(store, user, cart, uiStatus);
                break;
            case "View cart":
                ShowCart(store, user, cart, uiStatus);
                break;
            case "Checkout":
                await CheckoutAsync(store, user, cart, uiStatus);
                break;
            case "Add console stock":
                await AddStockAsync(store, user, uiStatus);
                break;
            case "Previous":
                sessionIsRunning = false;
                break;
        }
    }
}

static async Task BrowseConsolesAsync(StoreService store, User user, ShoppingCart cart, UiStatus uiStatus)
{
    AnsiConsole.Clear();
    ShowStatusNotification(uiStatus);
    AnsiConsole.Write(new Rule("[cyan]Browse consoles[/]").RuleStyle("cyan"));
    string[] filterOptions =
    {
        "Show all",
        "Filter by type",
        "Filter by price range",
        "Filter by stock status",
        "Previous"
    };
    string filterChoice = AnsiConsole.Prompt(new SelectionPrompt<string>()
        .Title("Choose a filter")
        .AddChoices(filterOptions));
    if (filterChoice == "Previous")
    {
        return;
    }

    List<Product> consoles = store.Products.OrderBy(product => product.Name).ToList();
    if (filterChoice == "Filter by type")
    {
        List<string> typeOptions = consoles.Select(product => product.Type.ToString())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(type => type)
            .ToList();
        typeOptions.Add("Previous");
        string typeChoice = AnsiConsole.Prompt(new SelectionPrompt<string>()
            .Title("Choose a console type")
            .AddChoices(typeOptions));
        if (typeChoice == "Previous")
        {
            return;
        }

        consoles = consoles.Where(product =>
            string.Equals(product.Type.ToString(), typeChoice, StringComparison.OrdinalIgnoreCase)).ToList();
    }
    else if (filterChoice == "Filter by price range")
    {
        decimal minimumPrice = PricePrompt("Minimum price", 0);
        decimal maximumPrice = PricePrompt("Maximum price", minimumPrice);
        while (maximumPrice < minimumPrice)
        {
            AnsiConsole.MarkupLine("[red]Maximum price must be at least the minimum price.[/]");
            maximumPrice = PricePrompt("Maximum price", minimumPrice);
        }

        consoles = consoles.Where(console =>
            console.Price >= minimumPrice && console.Price <= maximumPrice).ToList();
    }
    else if (filterChoice == "Filter by stock status")
    {
        string stockChoice = AnsiConsole.Prompt(new SelectionPrompt<string>()
            .Title("Choose stock status")
            .AddChoices("In stock", "Out of stock", "Previous"));
        if (stockChoice == "Previous")
        {
            return;
        }

        StockStatus selectedStockStatus = stockChoice == "In stock"
            ? StockStatus.InStock
            : StockStatus.OutOfStock;
        consoles = consoles.Where(product =>
            product.ToStockStatus() == selectedStockStatus).ToList();
    }

    if (consoles.Count == 0)
    {
        AnsiConsole.MarkupLine("[yellow]No consoles match that filter.[/]");
        return;
    }

    WriteConsoleTable(consoles);
    List<string> consoleChoices = consoles.Select(product =>
        $"{Markup.Escape(product.Name)} | {Markup.Escape(product.Type.ToString())} | {product.Price.FormatUsd()} | {product.Stock} in stock | ID {Markup.Escape(product.Id)}")
        .ToList();
    consoleChoices.Add("Previous");
    List<string> selectedChoices = AnsiConsole.Prompt(new MultiSelectionPrompt<string>()
        .Title("Select products")
        .NotRequired()
        .PageSize(10)
        .AddChoices(consoleChoices));

    if (selectedChoices.Contains("Previous", StringComparer.Ordinal)
        || selectedChoices.Count == 0)
    {
        return;
    }

    List<CartItem> selectedItems = new List<CartItem>();
    foreach (string selectedChoice in selectedChoices)
    {
        int selectedIndex = consoleChoices.IndexOf(selectedChoice);
        if (selectedIndex >= 0 && selectedIndex < consoles.Count)
        {
            selectedItems.Add(new CartItem
            {
                ConsoleId = consoles[selectedIndex].Id,
                Quantity = 1
            });
        }
    }

    if (selectedItems.Count == 0)
    {
        return;
    }

    string actionChoice = AnsiConsole.Prompt(new SelectionPrompt<string>()
        .Title($"Action for {selectedItems.Count} selected product(s)")
        .AddChoices("Add selected to cart", "Buy selected products", "Previous"));
    if (actionChoice == "Previous")
    {
        return;
    }

    if (actionChoice == "Add selected to cart")
    {
        foreach (CartItem item in selectedItems)
        {
            cart.AddItem(item.ConsoleId);
        }

        uiStatus.Message = selectedItems.Count == 1
            ? "Item added to cart"
            : $"{selectedItems.Count} items added to cart";
        AnsiConsole.Clear();
        ShowStatusNotification(uiStatus);
        return;
    }

    if (!store.HasEnoughStock(selectedItems))
    {
        await store.AddUnavailableItemsToWaitingListAsync(user, selectedItems);
        return;
    }

    if (await CheckoutItemsAsync(store, user, selectedItems))
    {
        ShowPaymentCompleted(uiStatus);
    }
}

static void WriteConsoleTable(IEnumerable<Product> products)
{
    Table table = new Table()
        .Border(TableBorder.Rounded)
        .AddColumn("Product")
        .AddColumn("Category")
        .AddColumn("Price")
        .AddColumn("Stock");
    foreach (Product product in products)
    {
        table.AddRow(
            Markup.Escape(product.Name),
            Markup.Escape(product.Type.ToString()),
            product.Price.FormatUsd(),
            $"{product.Stock} ({Markup.Escape(product.ToStockStatus().ToString())})");
    }

    AnsiConsole.Write(table);
}

static void ShowCart(StoreService store, User user, ShoppingCart cart, UiStatus uiStatus)
{
    AnsiConsole.Clear();
    ShowStatusNotification(uiStatus);
    AnsiConsole.Write(new Rule("[cyan]Your cart[/]").RuleStyle("cyan"));
    if (cart.Items.Count == 0)
    {
        AnsiConsole.MarkupLine("[yellow]Your cart is empty.[/]");
        AnsiConsole.Prompt(new SelectionPrompt<string>()
            .Title("Cart")
            .AddChoices("Previous"));
        return;
    }

    Dictionary<string, Product> productsById = store.Products.ToProductDictionary();
    Table table = new Table()
        .Border(TableBorder.Rounded)
        .AddColumn("Product")
        .AddColumn("Quantity")
        .AddColumn("Price");
    decimal total = 0;
    foreach (CartItem item in cart.Items)
    {
        if (productsById.TryGetValue(item.ConsoleId, out Product? product))
        {
            decimal itemPrice = product.Price * item.Quantity;
            total += itemPrice;
            table.AddRow(Markup.Escape(product.Name), item.Quantity.ToString(), itemPrice.FormatUsd());
        }
    }

    AnsiConsole.Write(table);
    AnsiConsole.Write(new Panel(
            $"Items total: {total.FormatUsd()}\nDiscounts are calculated at checkout.\nTotal before delivery: {total.FormatUsd()}")
        .Header("Summary")
        .Border(BoxBorder.Rounded));
    AnsiConsole.Prompt(new SelectionPrompt<string>()
        .Title("Cart")
        .AddChoices("Previous"));
}

static async Task CheckoutAsync(StoreService store, User user, ShoppingCart cart, UiStatus uiStatus)
{
    AnsiConsole.Clear();
    ShowStatusNotification(uiStatus);
    AnsiConsole.Write(new Rule("[cyan]Checkout[/]").RuleStyle("cyan"));
    if (cart.Items.Count == 0)
    {
        AnsiConsole.MarkupLine("[yellow]Your cart is empty.[/]");
        return;
    }

    if (!store.HasEnoughStock(cart.Items))
    {
        await store.AddUnavailableItemsToWaitingListAsync(user, cart.Items);
        return;
    }

    string checkoutChoice = AnsiConsole.Prompt(new SelectionPrompt<string>()
        .Title("Checkout")
        .AddChoices("Continue to payment", "Previous"));
    if (checkoutChoice == "Previous"
        || !AnsiConsole.Prompt(new ConfirmationPrompt("Continue to payment?")))
    {
        return;
    }

    bool orderPlaced = await CheckoutItemsAsync(store, user, cart.Items);
    if (orderPlaced)
    {
        cart.Clear();
        ShowPaymentCompleted(uiStatus);
    }
}

static async Task<bool> CheckoutItemsAsync(StoreService store, User user, List<CartItem> items)
{
    AnsiConsole.MarkupLine("Enter card details. Only the last four digits are retained with the order.");
    AnsiConsole.MarkupLine("Example: card number 1234-5678-9012-3456, expiry 12/29, CVV 123.");
    string cardNumber = AnsiConsole.Prompt(new TextPrompt<string>("Card number")
        .Validate(value =>
        {
            string normalized = value.Replace(" ", "").Replace("-", "");
            return normalized.Length >= 12
                && normalized.Length <= 19
                && normalized.All(char.IsDigit)
                    ? ValidationResult.Success()
                    : ValidationResult.Error("[red]Enter 12–19 digits.[/]");
        }))
        .Replace(" ", "")
        .Replace("-", "");
    string expiryDate = AnsiConsole.Prompt(new TextPrompt<string>("Expiry date")
        .DefaultValue("12/29")
        .Validate(value => string.IsNullOrWhiteSpace(value)
            ? ValidationResult.Error("[red]Expiry date is required.[/]")
            : ValidationResult.Success()));
    string securityCode = AnsiConsole.Prompt(new TextPrompt<string>("CVV")
        .Secret()
        .Validate(value => (value.Length == 3 || value.Length == 4) && value.All(char.IsDigit)
            ? ValidationResult.Success()
            : ValidationResult.Error("[red]CVV must contain 3 or 4 digits.[/]")));

    TransportMethod[] transportMethods =
    {
        new StandardTransport(),
        new ExpressTransport(),
        new OvernightTransport()
    };
    List<string> transportChoices = transportMethods.Select(method =>
        $"{Markup.Escape(method.Name)} - {method.GetPrice().FormatUsd()}").ToList();
    transportChoices.Add("Previous");
    string transportChoice = AnsiConsole.Prompt(new SelectionPrompt<string>()
        .Title("Choose a delivery method")
        .AddChoices(transportChoices));
    if (transportChoice == "Previous")
    {
        return false;
    }

    int transportIndex = transportChoices.IndexOf(transportChoice);
    WriteCheckoutSummaryTable(store, user, items, transportMethods[transportIndex]);

    CardPayment payment = new CardPayment
    {
        CardNumber = cardNumber,
        ExpiryDate = expiryDate,
        SecurityCode = securityCode
    };

    bool orderPlaced = false;
    string paymentOption = AnsiConsole.Prompt(new SelectionPrompt<string>()
        .Title("Payment option")
        .AddChoices("Pay in full", "24-month installments", "Previous"));
    if (paymentOption == "Previous")
    {
        return false;
    }

    bool useInstallments = paymentOption == "24-month installments";
    await AnsiConsole.Progress()
        .AutoClear(false)
        .StartAsync(async context =>
        {
            ProgressTask task = context.AddTask("[green]Processing payment[/]");
            orderPlaced = await store.PlaceOrderAsync(
                user,
                items,
                payment,
                transportMethods[transportIndex],
                useInstallments);
            task.Value = 100;
        });
    if (orderPlaced)
    {
        Order? placedOrder = store.Orders
            .Where(order => order.UserId == user.Id)
            .OrderByDescending(order => order.CreatedAt)
            .FirstOrDefault();
        WriteCheckoutSummaryTable(store, user, items, transportMethods[transportIndex], placedOrder);
        if (useInstallments)
        {
            AnsiConsole.MarkupLine("[yellow]Your 24-month installment plan is active; monthly deductions are applied when due.[/]");
        }

        AnsiConsole.Prompt(new SelectionPrompt<string>()
            .Title("Payment summary")
            .AddChoices("Previous"));
    }

    return orderPlaced;
}

static void WriteCheckoutSummaryTable(
    StoreService store,
    User user,
    List<CartItem> items,
    TransportMethod transportMethod,
    Order? completedOrder = null)
{
    Dictionary<string, Product> productsById = store.Products.ToProductDictionary();
    Table table = new Table()
        .Border(TableBorder.Rounded)
        .AddColumn("Order summary")
        .AddColumn("Amount");

    decimal originalItemsTotal = 0;
    foreach (CartItem item in items)
    {
        if (productsById.TryGetValue(item.ConsoleId, out Product? product))
        {
            decimal itemPrice = product.Price * item.Quantity;
            originalItemsTotal += itemPrice;
            table.AddRow(
                $"{Markup.Escape(product.Name)} x {item.Quantity}",
                itemPrice.FormatUsd());
        }
    }

    decimal deliveryCost = transportMethod.GetPrice();
    decimal originalTotal;
    List<string> promotions;
    decimal finalTotal;
    if (completedOrder == null)
    {
        (originalTotal, promotions, finalTotal) =
            store.CalculateOrderTotals(user, items, deliveryCost);
    }
    else
    {
        originalTotal = completedOrder.OriginalTotal;
        promotions = completedOrder.AppliedPromotions;
        finalTotal = completedOrder.FinalTotal;
        deliveryCost = originalTotal - originalItemsTotal;
    }

    decimal discountAmount = originalTotal - finalTotal;
    table.AddRow("Original price (items)", originalItemsTotal.FormatUsd());
    foreach (string promotion in promotions)
    {
        table.AddRow(Markup.Escape(promotion), "Applied");
    }

    table.AddRow("Promo/discount amount", discountAmount.FormatUsd());
    table.AddRow("Amount paid for items", (finalTotal - deliveryCost).FormatUsd());
    table.AddRow("Delivery cost", deliveryCost.FormatUsd());
    table.AddRow("Final total", finalTotal.FormatUsd());
    AnsiConsole.Write(table);
}

static async Task SubmitCvFromMenuAsync(StoreService store, User user)
{
    if (user.Status == UserStatus.Admin || user.Status == UserStatus.Staff)
    {
        AnsiConsole.MarkupLine("[red]Admins and Staff cannot submit CV applications.[/]");
        return;
    }

    AnsiConsole.Clear();
    AnsiConsole.Write(new Rule("[cyan]Submit CV[/]").RuleStyle("cyan"));
    string firstName = AnsiConsole.Prompt(new TextPrompt<string>("First name")
        .DefaultValue(user.FirstName)
        .Validate(value => string.IsNullOrWhiteSpace(value)
            ? ValidationResult.Error("[red]First name is required.[/]")
            : ValidationResult.Success()));
    string lastName = AnsiConsole.Prompt(new TextPrompt<string>("Last name")
        .DefaultValue(user.LastName)
        .Validate(value => string.IsNullOrWhiteSpace(value)
            ? ValidationResult.Error("[red]Last name is required.[/]")
            : ValidationResult.Success()));
    int age = AnsiConsole.Prompt(new TextPrompt<int>("Age")
        .Validate(value => value >= 16
            ? ValidationResult.Success()
            : ValidationResult.Error("[red]Applicant must be at least 16.[/]")));
    string nationality = RequiredText("Nationality");
    string languagesInput = AnsiConsole.Prompt(new TextPrompt<string>("Languages spoken (comma-separated)")
        .Validate(value => string.IsNullOrWhiteSpace(value)
            ? ValidationResult.Error("[red]Enter at least one language.[/]")
            : ValidationResult.Success()));
    string experience = RequiredText("Experience");

    if (!AnsiConsole.Prompt(new ConfirmationPrompt("Submit this CV application?")))
    {
        return;
    }

    CvApplication application = new CvApplication
    {
        UserId = user.Id,
        FirstName = firstName,
        LastName = lastName,
        Age = age,
        Nationality = nationality,
        Languages = languagesInput.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToList(),
        Experience = experience
    };
    if (!await store.SubmitCvAsync(user, application))
    {
        return;
    }
    await store.LogActivityAsync(user, "CV submitted", $"CV {application.Id} submitted by {user.Name}");
    AnsiConsole.MarkupLine("[green]CV submitted successfully.[/]");
    AnsiConsole.Prompt(new SelectionPrompt<string>()
        .Title("CV submission")
        .AddChoices("Previous"));
}

static async Task ShowInstallmentsAsync(StoreService store, User user)
{
    AnsiConsole.Clear();
    AnsiConsole.Write(new Rule("[cyan]Active installments[/]").RuleStyle("cyan"));
    await store.ProcessDueInstallmentsAsync();

    List<InstallmentPlan> plans = store.InstallmentPlans
        .Where(plan => plan.UserId == user.Id && plan.IsActive)
        .ToList();
    if (plans.Count == 0)
    {
        AnsiConsole.MarkupLine("[yellow]You have no active installment plans.[/]");
    }
    else
    {
        Table table = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn("Plan ID")
            .AddColumn("Months remaining")
            .AddColumn("Monthly deduction")
            .AddColumn("Remaining balance")
            .AddColumn("Next deduction");
        foreach (InstallmentPlan plan in plans)
        {
            table.AddRow(
                Markup.Escape(plan.Id),
                plan.MonthsRemaining.ToString(),
                plan.MonthlyPayment.FormatUsd(),
                plan.RemainingBalance.FormatUsd(),
                plan.NextPaymentDate.ToString("yyyy-MM-dd"));
        }

        AnsiConsole.Write(table);
    }

    AnsiConsole.Prompt(new SelectionPrompt<string>()
        .Title("Installments")
        .AddChoices("Previous"));
}

static async Task ManageUsersAsync(StoreService store, User admin)
{
    AnsiConsole.Clear();
    AnsiConsole.Write(new Rule("[cyan]Manage users[/]").RuleStyle("cyan"));
    if (admin.Status != UserStatus.Admin)
    {
        AnsiConsole.MarkupLine("[red]Only an Admin can manage users.[/]");
        return;
    }

    Table table = new Table()
        .Border(TableBorder.Rounded)
        .AddColumn("ID")
        .AddColumn("Name")
        .AddColumn("Email")
        .AddColumn("Role");
    foreach (User user in store.Users)
    {
        table.AddRow(
            Markup.Escape(user.Id),
            Markup.Escape($"{user.FirstName} {user.LastName}"),
            Markup.Escape(user.Email),
            Markup.Escape(user.Status.ToString()));
    }

    AnsiConsole.Write(table);
    string action = AnsiConsole.Prompt(new SelectionPrompt<string>()
        .Title("User actions")
        .AddChoices("Delete user by ID", "Previous"));
    if (action == "Previous")
    {
        return;
    }

    string userId = AnsiConsole.Prompt(new TextPrompt<string>("User ID to delete")
        .Validate(value => string.IsNullOrWhiteSpace(value)
            ? ValidationResult.Error("[red]User ID is required.[/]")
            : ValidationResult.Success()));
    User? selectedUser = store.Users.FirstOrDefault(candidate =>
        string.Equals(candidate.Id, userId, StringComparison.OrdinalIgnoreCase));
    if (selectedUser == null)
    {
        AnsiConsole.MarkupLine("[red]User not found.[/]");
        return;
    }

    if (selectedUser.Id == admin.Id)
    {
        AnsiConsole.MarkupLine("[red]You cannot delete your own active account.[/]");
        return;
    }

    if (AnsiConsole.Prompt(new ConfirmationPrompt(
            $"Delete {Markup.Escape(selectedUser.FirstName)} {Markup.Escape(selectedUser.LastName)} ({Markup.Escape(selectedUser.Id)})?")))
    {
        await store.DeleteUserAsync(admin, selectedUser.Id);
    }
}

static async Task AdminConsoleAsync(StoreService store, User admin)
{
    while (true)
    {
        AnsiConsole.Clear();
        AnsiConsole.Write(new Rule("[cyan]Admin console[/]").RuleStyle("cyan"));
        string action = AnsiConsole.Prompt(new SelectionPrompt<string>()
            .Title("Choose an Admin action")
            .AddChoices(
                "View users / delete by ID",
                "View activity logs",
                "View employees / review CVs / fire employee",
                "Add product",
                "Edit product record",
                "Delete product",
                "Previous"));

        switch (action)
        {
            case "View users / delete by ID":
                await ManageUsersAsync(store, admin);
                break;
            case "View activity logs":
                ViewActivityLogs(store, admin);
                break;
            case "View employees / review CVs / fire employee":
                await ManageEmployeesAsync(store, admin);
                break;
            case "Add product":
                await AddProductFromConsoleAsync(store, admin);
                break;
            case "Edit product record":
                await EditProductFromConsoleAsync(store, admin);
                break;
            case "Delete product":
                await DeleteProductFromConsoleAsync(store, admin);
                break;
            case "Previous":
                return;
        }
    }
}

static void ViewActivityLogs(StoreService store, User admin)
{
    AnsiConsole.Clear();
    AnsiConsole.Write(new Rule("[cyan]Activity logs[/]").RuleStyle("cyan"));
    if (admin.Status != UserStatus.Admin)
    {
        AnsiConsole.MarkupLine("[red]Only an Admin can view activity logs.[/]");
        return;
    }

    Table table = new Table()
        .Border(TableBorder.Rounded)
        .AddColumn("Date and time")
        .AddColumn("User")
        .AddColumn("Activity")
        .AddColumn("Details");
    foreach (ActivityLog log in store.ActivityLogs.OrderByDescending(item => item.Timestamp))
    {
        table.AddRow(
            log.Timestamp.ToString("yyyy-MM-dd HH:mm:ss.fff"),
            Markup.Escape(log.UserName),
            Markup.Escape(log.ActivityType),
            Markup.Escape(log.Details));
    }

    AnsiConsole.Write(table);
    AnsiConsole.Prompt(new SelectionPrompt<string>().Title("Activity logs").AddChoices("Previous"));
}

static async Task ManageEmployeesAsync(StoreService store, User admin)
{
    AnsiConsole.Clear();
    AnsiConsole.Write(new Rule("[cyan]Employees and CV applications[/]").RuleStyle("cyan"));
    if (admin.Status != UserStatus.Admin)
    {
        AnsiConsole.MarkupLine("[red]Only an Admin can manage employees.[/]");
        return;
    }

    List<Employee> activeEmployees = store.Employees.Where(employee => employee.IsActive).ToList();
    Table employeeTable = new Table()
        .Border(TableBorder.Rounded)
        .AddColumn("ID")
        .AddColumn("Name")
        .AddColumn("Age")
        .AddColumn("Nationality")
        .AddColumn("Languages")
        .AddColumn("Experience")
        .AddColumn("Position")
        .AddColumn("Salary")
        .AddColumn("Tenure");
    foreach (Employee employee in activeEmployees)
    {
        employeeTable.AddRow(
            Markup.Escape(employee.Id),
            Markup.Escape(employee.FullName),
            employee.Age.ToString(),
            Markup.Escape(employee.Nationality),
            Markup.Escape(string.Join(", ", employee.Languages)),
            Markup.Escape(employee.Experience),
            Markup.Escape(employee.Position),
            employee.Salary.FormatUsd(),
            $"{employee.TenureYears} year(s)");
    }
    AnsiConsole.Write(employeeTable);

    Table cvTable = new Table()
        .Border(TableBorder.Rounded)
        .AddColumn("CV ID")
        .AddColumn("Applicant")
        .AddColumn("Age")
        .AddColumn("Nationality")
        .AddColumn("Languages")
        .AddColumn("Experience")
        .AddColumn("Confirmed")
        .AddColumn("Status");
    foreach (CvApplication application in store.CvApplications)
    {
        cvTable.AddRow(
            Markup.Escape(application.Id),
            Markup.Escape($"{application.FirstName} {application.LastName}"),
            application.Age.ToString(),
            Markup.Escape(application.Nationality),
            Markup.Escape(string.Join(", ", application.Languages)),
            Markup.Escape(application.Experience),
            application.IsConfirmed.ToString(),
            Markup.Escape(application.Status));
    }
    AnsiConsole.Write(cvTable);

    string action = AnsiConsole.Prompt(new SelectionPrompt<string>()
        .Title("Employee actions")
        .AddChoices("Review pending CV", "Change employee position/salary", "Fire/remove employee", "Previous"));
    if (action == "Previous")
    {
        return;
    }

    if (action == "Review pending CV")
    {
        List<CvApplication> pending = store.CvApplications
            .Where(application => application.Status == "Pending")
            .ToList();
        if (pending.Count == 0)
        {
            AnsiConsole.MarkupLine("[yellow]There are no pending CV applications.[/]");
            return;
        }

        List<string> applicationChoices = pending
            .Select(application => $"{application.FirstName} {application.LastName} | {application.Id}")
            .ToList();
        applicationChoices.Add("Previous");
        string selected = AnsiConsole.Prompt(new SelectionPrompt<string>()
            .Title("Select an application")
            .AddChoices(applicationChoices));
        if (selected == "Previous")
        {
            return;
        }

        CvApplication selectedApplication = pending[applicationChoices.IndexOf(selected)];
        string decision = AnsiConsole.Prompt(new SelectionPrompt<string>()
            .Title("Review decision")
            .AddChoices("Confirm and hire", "Reject", "Previous"));
        if (decision == "Previous")
        {
            return;
        }

        bool isConfirmed = decision == "Confirm and hire";
        string position = isConfirmed ? RequiredText("Position") : string.Empty;
        decimal salary = isConfirmed ? PricePrompt("Salary", 40000m) : 0;
        await store.ReviewCvAsync(admin, selectedApplication.Id, isConfirmed, position, salary);
        return;
    }

    if (activeEmployees.Count == 0)
    {
        AnsiConsole.MarkupLine("[yellow]There are no active employees to update or remove.[/]");
        return;
    }

    List<string> employeeChoices = activeEmployees
        .Select(employee => $"{employee.FullName} | {employee.Id}")
        .ToList();
    employeeChoices.Add("Previous");
    string employeeChoice = AnsiConsole.Prompt(new SelectionPrompt<string>()
        .Title(action == "Change employee position/salary" ? "Select an employee to update" : "Select an employee to remove")
        .AddChoices(employeeChoices));
    if (employeeChoice == "Previous")
    {
        return;
    }

    Employee selectedEmployee = activeEmployees[employeeChoices.IndexOf(employeeChoice)];
    if (action == "Change employee position/salary")
    {
        string position = AnsiConsole.Prompt(new TextPrompt<string>("Position")
            .DefaultValue(selectedEmployee.Position)
            .Validate(value => string.IsNullOrWhiteSpace(value)
                ? ValidationResult.Error("[red]Position is required.[/]")
                : ValidationResult.Success()));
        decimal salary = PricePrompt("Salary", selectedEmployee.Salary);
        if (AnsiConsole.Prompt(new ConfirmationPrompt($"Save position and salary changes for {Markup.Escape(selectedEmployee.FullName)}?")))
        {
            await store.UpdateEmployeeAsync(admin, selectedEmployee.Id, position, salary);
        }
        return;
    }

    if (AnsiConsole.Prompt(new ConfirmationPrompt($"Remove {Markup.Escape(selectedEmployee.FullName)}?")))
    {
        await store.RemoveEmployeeAsync(admin, selectedEmployee.Id);
    }
}

static async Task AddProductFromConsoleAsync(StoreService store, User admin)
{
    AnsiConsole.Clear();
    AnsiConsole.Write(new Rule("[cyan]Add product[/]").RuleStyle("cyan"));
    if (admin.Status != UserStatus.Admin)
    {
        AnsiConsole.MarkupLine("[red]Only an Admin can add products.[/]");
        return;
    }

    string name = RequiredText("Product name");
    List<string> types = Enum.GetNames<ProductType>().OrderBy(type => type).ToList();
    string typeChoice = AnsiConsole.Prompt(new SelectionPrompt<string>()
        .Title("Product type")
        .AddChoices(types.Append("Previous")));
    if (typeChoice == "Previous")
    {
        return;
    }

    decimal price = PricePrompt("Price", 0);
    int stock = AnsiConsole.Prompt(new TextPrompt<int>("Initial stock")
        .DefaultValue(0)
        .Validate(value => value >= 0
            ? ValidationResult.Success()
            : ValidationResult.Error("[red]Stock cannot be negative.[/]")));
    await store.AddProductAsync(admin, new Product
    {
        Id = Guid.NewGuid().ToString(),
        Name = name,
        Type = Enum.Parse<ProductType>(typeChoice),
        Price = price,
        Stock = stock
    });
}

static async Task DeleteProductFromConsoleAsync(StoreService store, User admin)
{
    AnsiConsole.Clear();
    AnsiConsole.Write(new Rule("[cyan]Delete product[/]").RuleStyle("cyan"));
    if (admin.Status != UserStatus.Admin)
    {
        AnsiConsole.MarkupLine("[red]Only an Admin can delete products.[/]");
        return;
    }

    if (store.Products.Count == 0)
    {
        AnsiConsole.MarkupLine("[yellow]There are no products to delete.[/]");
        return;
    }

    WriteConsoleTable(store.Products);
    List<string> productChoices = store.Products
        .Select(product => $"{Markup.Escape(product.Name)} | ID {Markup.Escape(product.Id)}")
        .ToList();
    productChoices.Add("Previous");
    string choice = AnsiConsole.Prompt(new SelectionPrompt<string>()
        .Title("Select a product to delete")
        .AddChoices(productChoices));
    if (choice == "Previous")
    {
        return;
    }

    Product product = store.Products[productChoices.IndexOf(choice)];
    if (AnsiConsole.Prompt(new ConfirmationPrompt(
            $"Permanently delete {Markup.Escape(product.Name)} (ID {Markup.Escape(product.Id)})?")))
    {
        if (await store.DeleteProductAsync(admin, product.Id))
        {
            AnsiConsole.MarkupLine($"[green]Product {Markup.Escape(product.Name)} deleted successfully.[/]");
        }
    }
}

static async Task EditProductFromConsoleAsync(StoreService store, User admin)
{
    AnsiConsole.Clear();
    AnsiConsole.Write(new Rule("[cyan]Edit product record[/]").RuleStyle("cyan"));
    if (admin.Status != UserStatus.Admin)
    {
        AnsiConsole.MarkupLine("[red]Only an Admin can edit products.[/]");
        return;
    }

    if (store.Products.Count == 0)
    {
        AnsiConsole.MarkupLine("[yellow]There are no products to edit.[/]");
        return;
    }

    WriteConsoleTable(store.Products);
    List<string> productChoices = store.Products
        .Select(product => $"{Markup.Escape(product.Name)} | ID {Markup.Escape(product.Id)}")
        .ToList();
    productChoices.Add("Previous");
    string choice = AnsiConsole.Prompt(new SelectionPrompt<string>()
        .Title("Select a product record")
        .AddChoices(productChoices));
    if (choice == "Previous")
    {
        return;
    }

    Product product = store.Products[productChoices.IndexOf(choice)];
    decimal price = PricePrompt("Price", product.Price);
    int stock = AnsiConsole.Prompt(new TextPrompt<int>("Stock")
        .DefaultValue(product.Stock)
        .Validate(value => value >= 0
            ? ValidationResult.Success()
            : ValidationResult.Error("[red]Stock cannot be negative.[/]")));
    if (AnsiConsole.Prompt(new ConfirmationPrompt($"Save changes to {Markup.Escape(product.Name)}?")))
    {
        await store.UpdateProductAsync(admin, product.Id, price, stock);
    }
}

static async Task AddStockAsync(StoreService store, User user, UiStatus uiStatus)
{
    AnsiConsole.Clear();
    ShowStatusNotification(uiStatus);
    AnsiConsole.Write(new Rule("[cyan]Add console stock[/]").RuleStyle("cyan"));
    List<Product> consoles = store.Products.OrderBy(product => product.Name).ToList();
    if (consoles.Count == 0)
    {
        AnsiConsole.MarkupLine("[yellow]No products are available to restock.[/]");
        return;
    }

    WriteConsoleTable(consoles);
    List<string> consoleChoices = consoles.Select(product =>
        $"{Markup.Escape(product.Name)} | {Markup.Escape(product.Type.ToString())} | ID {Markup.Escape(product.Id)}")
        .ToList();
    consoleChoices.Add("Previous");
    string consoleChoice = AnsiConsole.Prompt(new SelectionPrompt<string>()
        .Title("Choose a console to restock")
        .AddChoices(consoleChoices));
    if (consoleChoice == "Previous")
    {
        return;
    }

    int consoleIndex = consoleChoices.IndexOf(consoleChoice);
    int quantity = AnsiConsole.Prompt(new TextPrompt<int>("Number of units to add")
        .DefaultValue(1)
        .Validate(value => value > 0
            ? ValidationResult.Success()
            : ValidationResult.Error("[red]Quantity must be greater than zero.[/]")));
    if (!AnsiConsole.Prompt(new ConfirmationPrompt(
            $"Add {quantity} unit(s) to {Markup.Escape(consoles[consoleIndex].Name)}?")))
    {
        return;
    }

    await AnsiConsole.Status()
        .StartAsync("Saving stock...", async _ =>
            await store.AddStockAsync(user, consoles[consoleIndex].Id, quantity));
}

static void ShowStatusNotification(UiStatus uiStatus)
{
    if (!string.IsNullOrWhiteSpace(uiStatus.Message))
    {
        AnsiConsole.MarkupLine($"[green]{Markup.Escape(uiStatus.Message)}[/]");
    }
}

static void ShowPaymentCompleted(UiStatus uiStatus)
{
    uiStatus.Message = "Payment completed";
    AnsiConsole.Clear();
    ShowStatusNotification(uiStatus);
}

static string RequiredText(string label)
{
    return AnsiConsole.Prompt(new TextPrompt<string>(label)
        .Validate(value => string.IsNullOrWhiteSpace(value)
            ? ValidationResult.Error("[red]This field is required.[/]")
            : ValidationResult.Success()));
}

static decimal PricePrompt(string label, decimal defaultValue)
{
    return AnsiConsole.Prompt(new TextPrompt<decimal>(label)
        .DefaultValue(defaultValue)
        .Validate(value => value >= 0
            ? ValidationResult.Success()
            : ValidationResult.Error("[red]Enter a price of zero or more.[/]")));
}

sealed class UiStatus
{
    public string? Message { get; set; }
}
