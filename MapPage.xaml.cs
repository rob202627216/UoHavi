using System.Numerics;

namespace UoHavi;

public partial class MapPage : ContentPage
{
	public MapPage()
	{
		InitializeComponent();
        if (Gyroscope.Default.IsSupported) {
            Gyroscope.Default.ReadingChanged += GyroChanged;
            Gyroscope.Default.Start(SensorSpeed.UI);
        }

    }

    private void GyroChanged(object sender, GyroscopeChangedEventArgs e)
    {
        // Update UI Label with gyroscope state
        Vector3 myGyro = e.Reading.AngularVelocity;
        Map.Rotation += myGyro.Y * 1.7f; // + myGyro.Z * 1.77f;
    }
}