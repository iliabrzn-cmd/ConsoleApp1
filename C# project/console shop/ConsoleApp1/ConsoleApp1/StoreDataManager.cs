using ConsoleApp1.Helpers;
using ConsoleApp1.Models;

public class StoreDataManager
{
    private readonly string usersFile;
    private readonly string productsFile;
    private readonly string ordersFile;
    private readonly string installmentsFile;
    private readonly string employeesFile;
    private readonly string cvsFile;
    private readonly string logsFile;

    public StoreDataManager()
    {
        string dataFolder = Path.Combine(AppContext.BaseDirectory, "data");
        usersFile = Path.Combine(dataFolder, "users.json");
        productsFile = Path.Combine(dataFolder, "products.json");
        ordersFile = Path.Combine(dataFolder, "orders.json");
        installmentsFile = Path.Combine(dataFolder, "installments.json");
        employeesFile = Path.Combine(dataFolder, "employees.json");
        cvsFile = Path.Combine(dataFolder, "cvs.json");
        logsFile = Path.Combine(dataFolder, "logs.json");
    }

    public Task<List<User>> LoadUsersAsync()
    {
        return JsonFileHelper.ReadListAsync<User>(usersFile);
    }

    public bool ProductsFileExists => File.Exists(productsFile);

    public Task<List<Product>> LoadProductsAsync()
    {
        return JsonFileHelper.ReadListAsync<Product>(productsFile);
    }

    public Task<List<Order>> LoadOrdersAsync()
    {
        return JsonFileHelper.ReadListAsync<Order>(ordersFile);
    }

    public Task<List<InstallmentPlan>> LoadInstallmentPlansAsync()
    {
        return JsonFileHelper.ReadListAsync<InstallmentPlan>(installmentsFile);
    }

    public Task SaveInstallmentPlansAsync(List<InstallmentPlan> plans)
    {
        return JsonFileHelper.WriteAsync(installmentsFile, plans);
    }

    public Task<List<Employee>> LoadEmployeesAsync()
    {
        return JsonFileHelper.ReadListAsync<Employee>(employeesFile);
    }

    public Task SaveEmployeesAsync(List<Employee> employees)
    {
        return JsonFileHelper.WriteAsync(employeesFile, employees);
    }

    public Task<List<CvApplication>> LoadCvApplicationsAsync()
    {
        return JsonFileHelper.ReadListAsync<CvApplication>(cvsFile);
    }

    public Task SaveCvApplicationsAsync(List<CvApplication> applications)
    {
        return JsonFileHelper.WriteAsync(cvsFile, applications);
    }

    public Task<List<ActivityLog>> LoadActivityLogsAsync()
    {
        return JsonFileHelper.ReadListAsync<ActivityLog>(logsFile);
    }

    public Task SaveActivityLogsAsync(List<ActivityLog> logs)
    {
        return JsonFileHelper.WriteAsync(logsFile, logs);
    }

    public Task SaveUsersAsync(List<User> users)
    {
        return JsonFileHelper.WriteAsync(usersFile, users);
    }

    public Task SaveProductsAsync(List<Product> products)
    {
        return JsonFileHelper.WriteAsync(productsFile, products);
    }

    public Task SaveOrdersAsync(List<Order> orders)
    {
        return JsonFileHelper.WriteAsync(ordersFile, orders);
    }
}
