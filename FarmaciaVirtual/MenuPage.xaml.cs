using FarmaciaVirtual.Modelos;
using FarmaciaVirtual.Servicios;
using System.Collections.ObjectModel;

namespace FarmaciaVirtual;

public partial class MenuPage : ContentPage
{
    private ObservableCollection<Medicina> _medicinas;
    private readonly DatabaseService _databaseService;

    public MenuPage()
    {
        InitializeComponent();
        _databaseService = new DatabaseService();
        _medicinas = new ObservableCollection<Medicina>();
        MedicinasCollectionView.ItemsSource = _medicinas;
        LoadMedicinas();
    }

    private async void LoadMedicinas()
    {
        var medicinas = await _databaseService.GetMedicinasAsync();
        _medicinas.Clear();
        foreach (var medicina in medicinas)
        {
            medicina.PropertyChanged += OnMedicinaPropertyChanged;
            _medicinas.Add(medicina);
        }
    }

    private void OnMedicinaPropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Medicina.Subtotal))
        {
            UpdateTotal();
        }
    }

    private void OnIncrementClicked(object sender, EventArgs e)
    {
        if (sender is Button button && button.CommandParameter is Medicina medicina)
        {
            medicina.Cantidad++;
        }
    }

    private void OnDecrementClicked(object sender, EventArgs e)
    {
        if (sender is Button button && button.CommandParameter is Medicina medicina)
        {
            if (medicina.Cantidad > 0)
            {
                medicina.Cantidad--;
            }
        }
    }

    private void UpdateTotal()
    {
        var total = _medicinas.Sum(m => m.Subtotal);
        lblTotal.Text = $"Total: ${total:F2}";
    }

    private async void OnGenerarFacturaClicked(object sender, EventArgs e)
    {
        var medicinasSeleccionadas = _medicinas.Where(m => m.Cantidad > 0).ToList();

        if (!medicinasSeleccionadas.Any())
        {
            await DisplayAlert("Error", "Seleccione al menos una medicina", "OK");
            return;
        }

        var factura = new Factura
        {
            NumeroFactura = $"FAC-{DateTime.Now:yyyyMMddHHmmss}",
            Fecha = DateTime.Now,
            Subtotal = medicinasSeleccionadas.Sum(m => m.Subtotal),
        };

        // 👇 LOGICA DEL DESCUENTO (Actividad 2) 👇
        if (factura.Subtotal > 50)
        {
            // Aplica el 5% si supera los $50
            factura.Descuento = factura.Subtotal * 0.05m;
        }
        else
        {
            factura.Descuento = 0;
        }

        // Calculamos la base imponible (Subtotal - Descuento)
        decimal subtotalConDescuento = factura.Subtotal - factura.Descuento;

        // El IVA se calcula sobre el valor ya descontado
        factura.Impuesto = subtotalConDescuento * 0.12m;

        // Total final
        factura.Total = subtotalConDescuento + factura.Impuesto;
        // 👆 ------------------------------------- 👆

        var facturaId = await _databaseService.SaveFacturaAsync(factura, medicinasSeleccionadas);
        factura.Id = facturaId;

        await Navigation.PushAsync(new FacturaPage(factura));
    }
}