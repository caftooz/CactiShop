using System.Net.Http;
using CactiShop.Desktop.Services.Api;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CactiShop.Desktop.ViewModels;

/// <summary>Shared page state and resilient asynchronous command execution.</summary>
public abstract partial class PageViewModel : ObservableObject
{
    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string? _errorMessage;

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    public virtual Task OnNavigatedToAsync(object? parameter) => Task.CompletedTask;
    public virtual Task<bool> OnNavigatingFromAsync() => Task.FromResult(true);

    protected async Task RunAsync(Func<Task> action)
    {
        if (IsBusy) return;
        IsBusy = true;
        ErrorMessage = null;

        try
        {
            await action();
        }
        catch (ApiException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (HttpRequestException)
        {
            ErrorMessage = "Нет связи с сервером. Проверьте, что API запущено.";
        }
        catch (TaskCanceledException)
        {
            ErrorMessage = "Сервер не ответил вовремя.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Не удалось выполнить операцию: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }
}