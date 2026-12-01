using CactiShop.Desktop.Services.Interfaces;

namespace CactiShop.Desktop.Services;

internal sealed class EditConfig<T> : IEditConfig
{
    public List<FieldConfig> FieldConfigs { get; }
    private readonly Func<T, Task> _onChange;
    private readonly Func<T, Task> _onDelete;

    public EditConfig(List<FieldConfig> fieldConfigs, Func<T, Task> onChange, Func<T, Task> onDelete)
    {
        FieldConfigs = fieldConfigs ?? throw new ArgumentNullException(nameof(fieldConfigs));
        _onChange = onChange ?? throw new ArgumentNullException(nameof(onChange));
        _onDelete = onDelete ?? throw new ArgumentNullException(nameof(onDelete));
    }

    public Task ExecuteChangeAsync(object obj) => obj is T value
        ? _onChange(value) : Task.FromException(new ArgumentException($"Expected {typeof(T).Name}.", nameof(obj)));

    public Task ExecuteDeleteAsync(object obj) => obj is T value
        ? _onDelete(value) : Task.FromException(new ArgumentException($"Expected {typeof(T).Name}.", nameof(obj)));
}
