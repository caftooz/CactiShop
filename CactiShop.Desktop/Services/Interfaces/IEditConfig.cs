namespace CactiShop.Desktop.Services.Interfaces;

internal interface IEditConfig
{
    List<FieldConfig> FieldConfigs { get; }
    Task ExecuteChangeAsync(object obj);
    Task ExecuteDeleteAsync(object obj);
}
