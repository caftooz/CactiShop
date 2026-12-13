using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using CactiShop.Desktop.Enums;
using CactiShop.Desktop.Services.Interfaces;

namespace CactiShop.Desktop.Views;

public partial class UniversalEditWindow : Window
{
    private readonly object _targetObject;
    private readonly IEditConfig _config;
    private readonly IImageService _imageService;

    internal UniversalEditWindow(object targetObject, IEditConfig config, IImageService imageService, bool isNew = false, bool allowDelete = true)
    {
        InitializeComponent();
        Owner = Application.Current.MainWindow;
        _targetObject = targetObject ?? throw new ArgumentNullException(nameof(targetObject));
        _config = config ?? throw new ArgumentNullException(nameof(config));
        _imageService = imageService ?? throw new ArgumentNullException(nameof(imageService));
        Title = isNew ? "Добавление записи" : "Редактирование записи";
        if (isNew || !allowDelete) DeleteButton.Visibility = Visibility.Collapsed;
        BuildFields();
        CancelButton.Click += (_, _) => Close();
        SaveButton.Click += async (_, _) => await ExecuteAsync(_config.ExecuteChangeAsync);
        DeleteButton.Click += async (_, _) =>
        {
            if (MessageBox.Show("Удалить выбранную запись?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
                await ExecuteAsync(_config.ExecuteDeleteAsync);
        };
    }

    private void BuildFields()
    {
        var hasEditableField = false;
        foreach (var field in _config.FieldConfigs)
        {
            FieldsContainer.Children.Add(new TextBlock { Text = field.Label, Margin = new Thickness(0, 8, 0, 2), FontWeight = FontWeights.SemiBold });
            FrameworkElement editor;
            switch (field.EditType)
            {
                case EditType.ReadOnly:
                    editor = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
                    editor.SetBinding(TextBlock.TextProperty, new Binding(field.PropertyName) { Source = _targetObject });
                    break;
                case EditType.Number:
                case EditType.Text:
                    hasEditableField = true;
                    editor = new TextBox { Margin = new Thickness(0, 0, 0, 6), MinWidth = 250 };
                    editor.SetBinding(TextBox.TextProperty, new Binding(field.PropertyName)
                    { Source = _targetObject, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged, ValidatesOnExceptions = true });
                    break;
                case EditType.Date:
                    hasEditableField = true;
                    editor = new DatePicker { Margin = new Thickness(0, 0, 0, 6) };
                    editor.SetBinding(DatePicker.SelectedDateProperty, new Binding(field.PropertyName) { Source = _targetObject, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
                    break;
                case EditType.CheckBox:
                    hasEditableField = true;
                    editor = new CheckBox { Content = "Да / Нет", Margin = new Thickness(0, 0, 0, 6) };
                    editor.SetBinding(CheckBox.IsCheckedProperty, new Binding(field.PropertyName) { Source = _targetObject, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
                    break;
                case EditType.Array:
                    hasEditableField = true;
                    var combo = new ComboBox { ItemsSource = field.ItemsSource, DisplayMemberPath = field.MemberPath, SelectedValuePath = field.MemberPath, Margin = new Thickness(0, 0, 0, 6) };
                    combo.SetBinding(ComboBox.SelectedValueProperty, new Binding(field.PropertyName) { Source = _targetObject, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
                    editor = combo;
                    break;
                case EditType.Image:
                    hasEditableField = true;
                    var imagePanel = new StackPanel { Margin = new Thickness(0, 0, 0, 6) };
                    var preview = new Image { Width = 240, Height = 144, HorizontalAlignment = HorizontalAlignment.Left };
                    preview.SetBinding(TagProperty, new Binding(field.PropertyName)
                    {
                        Source = _targetObject,
                        Mode = BindingMode.TwoWay,
                        UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
                    });
                    preview.Loaded += async (_, _) =>
                    {
                        var url = preview.Tag as string;
                        var source = await _imageService.GetImageAsync(url);
                        if (Equals(preview.Tag, url)) preview.Source = source;
                    };
                    var choose = new Button { Content = "Загрузить изображение…", Margin = new Thickness(0, 4, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
                    choose.Click += async (_, _) =>
                    {
                        var file = new Microsoft.Win32.OpenFileDialog { Filter = "Изображения (*.jpg;*.jpeg;*.png;*.webp)|*.jpg;*.jpeg;*.png;*.webp" };
                        if (file.ShowDialog(this) != true) return;
                        choose.IsEnabled = SaveButton.IsEnabled = DeleteButton.IsEnabled = false;
                        try
                        {
                            var url = await _imageService.UploadImageAsync(file.FileName);
                            if (!IsLoaded) return;
                            preview.SetCurrentValue(TagProperty, url);
                            preview.Source = await _imageService.GetImageAsync(url);
                        }
                        catch (Exception ex)
                        {
                            if (IsLoaded) MessageBox.Show(this, ex.Message, "Ошибка загрузки", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                        finally { choose.IsEnabled = SaveButton.IsEnabled = DeleteButton.IsEnabled = true; }
                    };
                    imagePanel.Children.Add(preview); imagePanel.Children.Add(choose); editor = imagePanel;
                    break;
                default:
                    editor = new TextBlock { Text = "Тип поля не поддерживается", Foreground = System.Windows.Media.Brushes.DarkRed };
                    break;
            }
            FieldsContainer.Children.Add(editor);
        }
        if (!hasEditableField) SaveButton.Visibility = Visibility.Collapsed;
    }

    private async Task ExecuteAsync(Func<object, Task> action)
    {
        if (FieldsContainer.Children.OfType<FrameworkElement>().Any(Validation.GetHasError))
        {
            MessageBox.Show(this, "Проверьте значения полей.", "Ошибка ввода");
            return;
        }
        SaveButton.IsEnabled = DeleteButton.IsEnabled = false;
        try
        {
            await action(_targetObject);
            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Не удалось сохранить", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally { SaveButton.IsEnabled = DeleteButton.IsEnabled = true; }
    }
}
