using System.Linq;
using System.Security.Cryptography;
using ConsoleApp1.Models;

public delegate void StoreMessageHandler(string message);

public class StoreService
{
    private readonly StoreDataManager dataManager;

    public List<User> Users { get; set; } = new List<User>();
    public List<Product> Products { get; set; } = new List<Product>();
    public List<Order> Orders { get; set; } = new List<Order>();
    public List<InstallmentPlan> InstallmentPlans { get; set; } = new List<InstallmentPlan>();
    public List<Employee> Employees { get; set; } = new List<Employee>();
    public List<CvApplication> CvApplications { get; set; } = new List<CvApplication>();
    public List<ActivityLog> ActivityLogs { get; set; } = new List<ActivityLog>();
    public StoreMessageHandler? MessageHandler { get; set; }

    public StoreService(StoreDataManager dataManager)
    {
        this.dataManager = dataManager;
    }

    public async Task InitializeAsync()
    {
        Users = await dataManager.LoadUsersAsync();
        if (dataManager.ProductsFileExists)
        {
            Products = await dataManager.LoadProductsAsync();
        }
        else
        {
            Products = CreateDefaultProducts();
            await dataManager.SaveProductsAsync(Products);
        }
        Orders = await dataManager.LoadOrdersAsync();
        InstallmentPlans = await dataManager.LoadInstallmentPlansAsync();
        Employees = await dataManager.LoadEmployeesAsync();
        CvApplications = await dataManager.LoadCvApplicationsAsync();
        ActivityLogs = await dataManager.LoadActivityLogsAsync();
        await ProcessDueInstallmentsAsync();
        await SeedDefaultEmployeesAsync();
    }

    private static List<Product> CreateDefaultProducts()
    {
        return new List<Product>
        {
            new() { Id = "P001", Name = "PlayStation 5 Slim", Category = "Consoles", Price = 1499m, Stock = 12 },
            new() { Id = "P002", Name = "Xbox Series X", Category = "Consoles", Price = 1449m, Stock = 9 },
            new() { Id = "P003", Name = "Nintendo Switch OLED", Category = "Consoles", Price = 999m, Stock = 15 },
            new() { Id = "P004", Name = "DualSense Wireless Controller", Category = "Accessories", Price = 199m, Stock = 25 },
            new() { Id = "P005", Name = "Xbox Wireless Controller", Category = "Accessories", Price = 179m, Stock = 20 },
            new() { Id = "P006", Name = "Gaming Mechanical Keyboard", Category = "Peripherals", Price = 229m, Stock = 18 },
            new() { Id = "P007", Name = "Wireless Gaming Mouse", Category = "Peripherals", Price = 159m, Stock = 22 },
            new() { Id = "P008", Name = "Gaming Headset 7.1", Category = "Audio", Price = 189m, Stock = 16 },
            new() { Id = "P009", Name = "27\" 165Hz Gaming Monitor", Category = "Monitors", Price = 749m, Stock = 8 },
            new() { Id = "P010", Name = "1TB M.2 NVMe SSD", Category = "Components", Price = 249m, Stock = 14 },
            new() { Id = "P011", Name = "32GB USB 3.2 Flash Drive", Category = "Storage", Price = 49m, Stock = 40 },
            new() { Id = "P012", Name = "64GB microSD Card", Category = "Storage", Price = 39m, Stock = 35 },
            new() { Id = "P013", Name = "Retro Handheld Console", Category = "Consoles", Price = 219m, Stock = 11 },
            new() { Id = "P014", Name = "Controller Charging Dock", Category = "Accessories", Price = 79m, Stock = 19 },
            new() { Id = "P015", Name = "XL Desk Mat", Category = "Accessories", Price = 59m, Stock = 30 },
            new() { Id = "P016", Name = "HDMI 2.1 Cable", Category = "Cables", Price = 35m, Stock = 50 },
            new() { Id = "P017", Name = "Portable SSD 256GB", Category = "Storage", Price = 129m, Stock = 13 },
            new() { Id = "P018", Name = "Webcam Full HD", Category = "Peripherals", Price = 119m, Stock = 10 },
            new() { Id = "P019", Name = "Surge Protector Power Strip", Category = "Accessories", Price = 69m, Stock = 24 },
            new() { Id = "P020", Name = "Console Travel Hard Case", Category = "Accessories", Price = 89m, Stock = 17 }
        };
    }

    private async Task SeedDefaultEmployeesAsync()
    {
        if (Employees.Count > 0)
        {
            return;
        }

        Employees = new List<Employee>
        {
            new() { FullName = "Giorgi Beridze", Age = 28, Position = "Store Manager", Salary = 2400m, HiredAt = new DateTime(2023, 3, 1) },
            new() { FullName = "Nino Kapanadze", Age = 25, Position = "Sales Specialist", Salary = 1500m, HiredAt = new DateTime(2024, 6, 15) },
            new() { FullName = "Luka Maisuradze", Age = 23, Position = "Tech Support", Salary = 1650m, HiredAt = new DateTime(2025, 1, 10) },
            new() { FullName = "Mariam Lomidze", Age = 26, Position = "Inventory & Logistics", Salary = 1550m, HiredAt = new DateTime(2024, 11, 1) },
            new() { FullName = "Davit Gelashvili", Age = 31, Position = "Senior Consultant", Salary = 1950m, HiredAt = new DateTime(2022, 9, 20) }
        };
        await dataManager.SaveEmployeesAsync(Employees);
    }

    public async Task LogActivityAsync(User? user, string activityType, string details)
    {
        ActivityLogs.Add(new ActivityLog
        {
            UserId = user?.Id ?? string.Empty,
            Username = user?.Name ?? "Guest",
            EventType = activityType,
            Details = details,
            Timestamp = DateTime.Now
        });
        await dataManager.SaveActivityLogsAsync(ActivityLogs);
    }

    public async Task<bool> SubmitCvAsync(User submitter, CvApplication application)
    {
        if (submitter.Status == UserStatus.Admin || submitter.Status == UserStatus.Staff)
        {
            MessageHandler?.Invoke("Admins and Staff cannot submit CV applications.");
            return false;
        }

        if (application.UserId != submitter.Id || string.IsNullOrWhiteSpace(application.FirstName) ||
            string.IsNullOrWhiteSpace(application.LastName) || application.Age < 16 ||
            string.IsNullOrWhiteSpace(application.Nationality) || application.Languages.Count == 0 ||
            string.IsNullOrWhiteSpace(application.Experience))
        {
            MessageHandler?.Invoke("CV application details are invalid.");
            return false;
        }

        application.IsConfirmed = false;
        application.Status = "Pending";
        CvApplications.Add(application);
        await dataManager.SaveCvApplicationsAsync(CvApplications);
        return true;
    }

    public async Task<bool> ReviewCvAsync(User admin, string applicationId, bool isConfirmed, string position, decimal salary)
    {
        if (admin.Status != UserStatus.Admin)
        {
            MessageHandler?.Invoke("Only an Admin can review CV applications.");
            return false;
        }

        CvApplication? application = CvApplications.FirstOrDefault(item => item.Id == applicationId);
        if (application == null || application.Status != "Pending")
        {
            MessageHandler?.Invoke("Pending CV application not found.");
            return false;
        }

        if (isConfirmed && (string.IsNullOrWhiteSpace(position) || salary < 0))
        {
            MessageHandler?.Invoke("A position and non-negative salary are required to confirm a CV.");
            return false;
        }

        application.IsConfirmed = isConfirmed;
        application.Status = isConfirmed ? "Accepted" : "Rejected";
        if (isConfirmed)
        {
            Employees.Add(new Employee
            {
                FullName = $"{application.FirstName} {application.LastName}",
                Age = application.Age,
                Nationality = application.Nationality,
                Languages = new List<string>(application.Languages),
                Experience = application.Experience,
                Position = position,
                Salary = salary,
                HiredAt = DateTime.Now,
                IsActive = true
            });
            await dataManager.SaveEmployeesAsync(Employees);
        }

        await dataManager.SaveCvApplicationsAsync(CvApplications);
        await LogActivityAsync(admin, "CV reviewed", $"{application.Status} CV for {application.FirstName} {application.LastName}");
        return true;
    }

    public async Task<bool> UpdateEmployeeAsync(User admin, string employeeId, string position, decimal salary)
    {
        if (admin.Status != UserStatus.Admin)
        {
            MessageHandler?.Invoke("Only an Admin can update employees.");
            return false;
        }

        Employee? employee = Employees.FirstOrDefault(item => item.Id == employeeId && item.IsActive);
        if (employee == null || string.IsNullOrWhiteSpace(position) || salary < 0)
        {
            MessageHandler?.Invoke("Employee not found or position/salary values are invalid.");
            return false;
        }

        employee.Position = position;
        employee.Salary = salary;
        await dataManager.SaveEmployeesAsync(Employees);
        await LogActivityAsync(admin, "Employee updated", $"Updated {employee.FullName} ({employee.Id}); position {position}, salary {salary.FormatUsd()}");
        return true;
    }

    public async Task<bool> RemoveEmployeeAsync(User admin, string employeeId)
    {
        if (admin.Status != UserStatus.Admin)
        {
            MessageHandler?.Invoke("Only an Admin can remove employees.");
            return false;
        }

        Employee? employee = Employees.FirstOrDefault(item => item.Id == employeeId && item.IsActive);
        if (employee == null)
        {
            MessageHandler?.Invoke("Employee not found.");
            return false;
        }

        employee.IsActive = false;
        await dataManager.SaveEmployeesAsync(Employees);
        await LogActivityAsync(admin, "Employee removed", $"Removed {employee.FullName} ({employee.Id})");
        return true;
    }

    public async Task<bool> AddProductAsync(User admin, Product product)
    {
        if (admin.Status != UserStatus.Admin)
        {
            MessageHandler?.Invoke("Only an Admin can add products.");
            return false;
        }

        if (product.Price < 0 || product.Stock < 0 || string.IsNullOrWhiteSpace(product.Name))
        {
            MessageHandler?.Invoke("Product name, non-negative price, and non-negative stock are required.");
            return false;
        }

        List<Product> updatedProducts = await dataManager.LoadProductsAsync();
        updatedProducts.Add(product);
        await dataManager.SaveProductsAsync(updatedProducts);
        Products.Clear();
        Products.AddRange(updatedProducts);
        await LogActivityAsync(admin, "Product added", $"Added {product.Name} ({product.Id})");
        return true;
    }

    public async Task<bool> DeleteProductAsync(User admin, string productId)
    {
        if (admin.Status != UserStatus.Admin)
        {
            MessageHandler?.Invoke("Only an Admin can delete products.");
            return false;
        }

        Product? product = Products.FirstOrDefault(item => item.Id == productId);
        if (product == null)
        {
            MessageHandler?.Invoke("Product not found.");
            return false;
        }

        Products.Remove(product);
        await dataManager.SaveProductsAsync(Products);
        await LogActivityAsync(admin, "Product deleted", $"Deleted {product.Name} ({product.Id})");
        return true;
    }

    public async Task<bool> UpdateProductAsync(User admin, string productId, decimal price, int stock)
    {
        if (admin.Status != UserStatus.Admin)
        {
            MessageHandler?.Invoke("Only an Admin can edit products.");
            return false;
        }

        Product? product = Products.FirstOrDefault(item => item.Id == productId);
        if (product == null || price < 0 || stock < 0)
        {
            MessageHandler?.Invoke("Product not found or values are invalid.");
            return false;
        }

        product.Price = price;
        product.Stock = stock;
        await dataManager.SaveProductsAsync(Products);
        await LogActivityAsync(admin, "Product updated", $"Updated {product.Name} ({product.Id}); price {price.FormatUsd()}, stock {stock}");
        return true;
    }

    public async Task<User> RegisterUserAsync(
        string firstName,
        string lastName,
        UserStatus status,
        string email,
        string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] passwordHash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            100000,
            HashAlgorithmName.SHA256,
            32);

        User user = new User
        {
            FirstName = firstName.Trim(),
            LastName = lastName.Trim(),
            Username = $"{firstName.Trim()} {lastName.Trim()}",
            Role = status,
            Email = email.Trim(),
            PasswordSalt = Convert.ToBase64String(salt),
            PasswordHash = Convert.ToBase64String(passwordHash),
            RegisteredAt = DateTime.Now
        };

        Users.Add(user);
        await dataManager.SaveUsersAsync(Users);
        await LogActivityAsync(user, "Registration", $"Registered account for {user.Name}");
        return user;
    }

    public decimal GetDiscountPercent(UserStatus status)
    {
        return status.GetDiscountPercent();
    }

    public (decimal OriginalTotal, List<string> AppliedPromotions, decimal FinalTotal) CalculateOrderTotals(
        User user,
        IReadOnlyList<CartItem> items,
        decimal deliveryCost)
    {
        Dictionary<string, Product> productsById = Products.ToProductDictionary();
        decimal originalItemsTotal = items.Sum(item =>
            productsById[item.ConsoleId].Price * item.Quantity);
        decimal discountedItemsTotal = originalItemsTotal;
        List<string> appliedPromotions = new List<string>();

        decimal consoleDiscount = items.Sum(item =>
            productsById[item.ConsoleId].Type == ProductType.Consoles
                ? 50m * item.Quantity
                : 0m);
        if (consoleDiscount > 0)
        {
            decimal applied = Math.Min(consoleDiscount, discountedItemsTotal);
            discountedItemsTotal -= applied;
            appliedPromotions.Add($"$50 console discount per unit: -{applied.FormatUsd()}");
        }

        if (originalItemsTotal > 500m)
        {
            decimal applied = discountedItemsTotal * 0.10m;
            discountedItemsTotal -= applied;
            appliedPromotions.Add($"10% cart discount: -{applied.FormatUsd()}");
        }

        bool isReturningUser = Orders.Any(order => order.UserId == user.Id);
        if (user.Role == UserStatus.Premium || isReturningUser)
        {
            decimal applied = discountedItemsTotal * 0.05m;
            discountedItemsTotal -= applied;
            appliedPromotions.Add($"5% VIP/returning customer discount: -{applied.FormatUsd()}");
        }

        return (
            originalItemsTotal + deliveryCost,
            appliedPromotions,
            discountedItemsTotal + deliveryCost);
    }

    public async Task RecordSuccessfulLoginAsync(User user)
    {
        user.LastLoginAt = DateTime.Now;
        await dataManager.SaveUsersAsync(Users);
        await LogActivityAsync(user, "Login", $"User {user.Name} logged in");
    }

    public async Task<bool> AddStockAsync(User user, string consoleId, int quantity)
    {
        if (user.Status != UserStatus.Admin)
        {
            MessageHandler?.Invoke("Only an Admin can add stock.");
            return false;
        }

        if (quantity <= 0)
        {
            MessageHandler?.Invoke("Stock quantity must be greater than zero.");
            return false;
        }

        Product? console = Products.FirstOrDefault(item =>
            string.Equals(item.Id, consoleId, StringComparison.OrdinalIgnoreCase));

        if (console == null)
        {
            MessageHandler?.Invoke("Console not found.");
            return false;
        }

        console.Stock += quantity;
        await dataManager.SaveProductsAsync(Products);
        MessageHandler?.Invoke($"Added {quantity} {console.Name} product(s) to stock.");
        return true;
    }

    public async Task<bool> DeleteUserAsync(User admin, string userId)
    {
        if (admin.Status != UserStatus.Admin)
        {
            MessageHandler?.Invoke("Only an Admin can delete users.");
            return false;
        }

        User? user = Users.FirstOrDefault(item =>
            string.Equals(item.Id, userId, StringComparison.OrdinalIgnoreCase));
        if (user == null)
        {
            MessageHandler?.Invoke("User not found.");
            return false;
        }

        Users.Remove(user);
        await dataManager.SaveUsersAsync(Users);
        await LogActivityAsync(admin, "User deleted", $"Deleted user {user.Id} ({user.Name})");
        MessageHandler?.Invoke($"Deleted user {user.Id}.");
        return true;
    }

    public async Task ProcessDueInstallmentsAsync()
    {
        DateTime now = DateTime.Now;
        bool plansChanged = false;
        foreach (InstallmentPlan plan in InstallmentPlans.Where(item => !item.IsCompleted))
        {
            while (!plan.IsCompleted
                && plan.PaidMonths < plan.TotalMonths
                && plan.RemainingAmount > 0
                && plan.NextDeductionDate <= now)
            {
                decimal deduction = plan.PaidMonths == plan.TotalMonths - 1
                    ? plan.RemainingAmount
                    : Math.Min(plan.MonthlyPayment, plan.RemainingAmount);
                plan.RemainingAmount -= deduction;
                plan.PaidMonths++;
                plan.NextDeductionDate = plan.NextDeductionDate.AddMonths(1);
                plan.IsCompleted = plan.PaidMonths >= plan.TotalMonths || plan.RemainingAmount <= 0;
                plansChanged = true;
            }
        }

        if (plansChanged)
        {
            await dataManager.SaveInstallmentPlansAsync(InstallmentPlans);
        }
    }

    public bool HasEnoughStock(List<CartItem> items)
    {
        if (items.Count == 0 || items.Any(item => item.Quantity <= 0))
        {
            return false;
        }

        Dictionary<string, Product> productsById = Products.ToProductDictionary();

        return items.All(item =>
            productsById.TryGetValue(item.ConsoleId, out Product? product)
            && product.IsInStock()
            && product.Stock >= item.Quantity);
    }

    public async Task AddUnavailableItemsToWaitingListAsync(User user, List<CartItem> items)
    {
        Dictionary<string, Product> productsById = Products.ToProductDictionary();

        foreach (CartItem item in items)
        {
            if (productsById.TryGetValue(item.ConsoleId, out Product? product)
                && product.Stock < item.Quantity)
            {
                MessageHandler?.Invoke($"{product.Name} is out of stock.");
            }
        }

        await Task.CompletedTask;
    }

    public async Task<bool> PlaceOrderAsync(
        User user,
        List<CartItem> items,
        PaymentMethod paymentMethod,
        TransportMethod transportMethod,
        bool useInstallments = false)
    {
        if (!HasEnoughStock(items))
        {
            await AddUnavailableItemsToWaitingListAsync(user, items);
            return false;
        }

        bool paymentAccepted = await paymentMethod.ProcessPaymentAsync();
        if (!paymentAccepted)
        {
            MessageHandler?.Invoke("The card details were not accepted. The order was not placed.");
            return false;
        }

        Dictionary<string, Product> productsById = Products.ToProductDictionary();
        (decimal originalTotal, List<string> appliedPromotions, decimal finalTotal) =
            CalculateOrderTotals(user, items, transportMethod.GetPrice());
        foreach (CartItem item in items)
        {
            productsById[item.ConsoleId].Stock -= item.Quantity;
        }

        Order order = new Order
        {
            UserId = user.Id,
            Items = items.Select(item => new CartItem
            {
                ConsoleId = item.ConsoleId,
                Quantity = item.Quantity
            }).ToList(),
            OriginalTotal = originalTotal,
            AppliedPromotions = appliedPromotions,
            FinalTotal = finalTotal,
            PaymentMethod = $"Card ending {paymentMethod.LastFourDigits}",
            CreatedAt = DateTime.Now
        };

        Orders.Add(order);
        if (useInstallments)
        {
            InstallmentPlans.Add(new InstallmentPlan
            {
                UserId = user.Id,
                OrderId = order.Id,
                TotalAmount = order.FinalTotal,
                RemainingAmount = order.FinalTotal,
                MonthlyPayment = Math.Round(order.FinalTotal / 24m, 2),
                TotalMonths = 24,
                PaidMonths = 0,
                NextDeductionDate = DateTime.Now.AddMonths(1),
                IsCompleted = false
            });
            await dataManager.SaveInstallmentPlansAsync(InstallmentPlans);
        }

        await dataManager.SaveProductsAsync(Products);
        await dataManager.SaveOrdersAsync(Orders);

        string purchasedItems = string.Join(", ", order.Items.Select(item =>
            $"{productsById[item.ConsoleId].Name} x {item.Quantity}"));
        await LogActivityAsync(user, "Purchase", $"Purchased {purchasedItems}; total {order.FinalTotal.FormatUsd()}");
        MessageHandler?.Invoke($"Order placed. Total: {order.FinalTotal.FormatUsd()}");
        return true;
    }
}
