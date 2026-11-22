using Java.Interop;
using ZXing.Net.Maui;
using ZXing.Net.Maui.Controls;

namespace UoHavi
{
    public partial class MainPage : ContentPage
    {

        public MainPage()
        {
            InitializeComponent();

            Reader.Options = new BarcodeReaderOptions
            {
                Formats = BarcodeFormat.QrCode,
                AutoRotate = true,
                TryHarder = true
            };
        }

        private async void OnStartClicked(object? sender, EventArgs e)
        {
            Reader.IsVisible = true;
            Reader.IsDetecting = true;
        }

        private void DataDetected(object sender, BarcodeDetectionEventArgs e) {
            var result = e.Results.FirstOrDefault();

            if (result != null) {
                Dispatcher.Dispatch(async () =>
                {
                    Reader.IsDetecting = false;
                    Reader.IsVisible = false;

                    if (!result.Value.Contains("uohavi_code")) {
                        // cheap measure for now, but acts as a temporary form of validation
                        DataLabel.Text = "Invalid QR code. Please scan a QR code on campus.";
                    }
                    else {
                        string[] reader_data = result.Value.Split(',');
                        string dataMap = reader_data[1];
                        float dataX = float.Parse(reader_data[2]);
                        float dataY = float.Parse(reader_data[3]);
                        int dataFloor = int.Parse(reader_data[4]);
                        await Navigation.PushAsync(new MapPage(dataMap, dataX, dataY, dataFloor));
                    }
                    DataLabel.Text = $"Data: {result.Value}";
                });
            }
        }
    }
}
