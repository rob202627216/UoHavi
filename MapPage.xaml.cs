using Microsoft.Maui.Controls.Shapes;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Reflection;

namespace UoHavi;

public class MyMapData {
    public List<FloorData> allFloors = new List<FloorData>();
}
public class FloorData {
    public string floor { get; set; }
    public int[][] points { get; set; }
    public int[][] links { get; set; }
    public int[] safeLinks { get; set; }
    public int[] upDowns { get; set; }
}

public partial class MapPage : ContentPage
{
    private List<int> reguPath = new List<int>();
    private List<int> safePath = new List<int>();
    private int currentFloor = 0;
    private int currentPoint = 0;
    private int destinationFloor = 0;
    private int destinationPoint = 1;
    private float THRESHOLD = 1.1f;
    private double distanceToNorth = 0;
    private double lastAngle = 0.0;
    private double lastPersonaRot = 0.0;
    private double jitterThreshold = 4.0;
    private bool cachedNorthOffset = false;
    bool usingSafeMode = false; // accessibility paths

    Color reguPathColour = Color.FromArgb("#D7F77C"); // normal path colour
    Color safePathColour = Color.FromArgb("#3859FF"); // colour for accessibility paths

    private List<View> reguLinks = new List<View>();
    private List<View> safeLinks = new List<View>();

    private MyMapData map;

	public MapPage(string targetMap, int startPoint, int startFloor) {
		InitializeComponent();

        MapBack.Source = $"img_{targetMap}_floor{startFloor}";
        currentPoint = startPoint;
        currentFloor = startFloor;

        LoadMapData(targetMap);

        if (currentFloor != destinationFloor) {
            Pin.IsVisible = false;
        }

        // start monitoring
        if (Compass.Default.IsSupported) {
            Compass.Default.ReadingChanged += CompassChanged;
            Compass.Default.Start(SensorSpeed.Game);
        }
        if (Accelerometer.Default.IsSupported) {
            Accelerometer.Default.ReadingChanged += AccelChanged;
            Accelerometer.Default.Start(SensorSpeed.Game);
        }
    }

    private async void OnSafeButtonClick(object? sender, EventArgs e)
    {
        usingSafeMode = !usingSafeMode;
        if (usingSafeMode)
        {
            SafeModeButton.Source = "img_safe_button_on";
        }
        else {
            SafeModeButton.Source = "img_safe_button_off";
        }
        TogglePathVisibility(reguLinks, !usingSafeMode);
        TogglePathVisibility(safeLinks, usingSafeMode);
    }
    private void TogglePathVisibility(List<View> linker, bool toggle) {
        foreach (View v in linker) {
            v.IsVisible = toggle;
        }
    }

    private async void LoadMapData(string mapName)
    {
        using Stream fileStream = await FileSystem.Current.OpenAppPackageFileAsync($"Maps/{mapName}_data.json");
        using StreamReader r = new StreamReader(fileStream);

        string content = await r.ReadToEndAsync();
        map = JsonConvert.DeserializeObject<MyMapData>(content);

        Persona.TranslationX = map.allFloors[currentFloor].points[currentPoint][0];
        Persona.TranslationX = map.allFloors[currentFloor].points[currentPoint][1];

        reguPath = MapOutPath(map.allFloors[currentFloor], false);
        safePath = MapOutPath(map.allFloors[currentFloor], true);

        DrawLinks(map.allFloors[currentFloor], reguPath, reguLinks, reguPathColour);
        DrawLinks(map.allFloors[currentFloor], safePath, safeLinks, safePathColour);

        // hide safe mode path by default
        TogglePathVisibility(safeLinks, usingSafeMode);
    }

    private List<int> MapOutPath(FloorData floor, bool findSafestWay) {
        List<int> newPath = new List<int>();
        bool foundIt = false;
        int pointer = currentPoint;

        newPath.Add(pointer);

        while (pointer < floor.links.Length) {
            for (int i = 0; i < floor.links[pointer].Length; i++)
            {
                if (findSafestWay && !floor.safeLinks.Contains(floor.links[pointer][i])) { continue; } // not the safest route.
                newPath.Add(floor.links[pointer][i]);

                if (currentFloor != destinationFloor)
                {
                    // look for nearest updown
                    if (floor.upDowns.Contains(floor.links[pointer][i]))
                    {
                        foundIt = true;
                        break;
                    }
                }
                else
                {
                    // look for destinationPoint
                    if (destinationPoint == floor.links[pointer][i])
                    {
                        foundIt = true;
                        break;
                    }
                }
            }
            if (foundIt) { break; }
            pointer++;
        }

        return newPath;
    }

    private void DrawLinks(FloorData floor, List<int> floorPath, List<View> linker, Color pathColour) {
        for (int i = 0; i < floorPath.Count; i++)
        {
            int pointer = floorPath[i];
            double startX = floor.points[pointer][0] * -1;
            double startY = floor.points[pointer][1] * -1;

            for (int j = 0; j < floor.links[pointer].Length; j++) {
                int target = floor.links[pointer][j];
                if (!floorPath.Contains(target)) { continue; } // don't draw links we don't need

                double endX = floor.points[target][0] * -1;
                double endY = floor.points[target][1] * -1;

                Line linkLine = new Line()
                {
                    Stroke = pathColour,
                    StrokeThickness = 24,
                    X1 = startX + 750,
                    Y1 = startY + 750,
                    X2 = endX + 750,
                    Y2 = endY + 750
                };
                linkLine.TranslationX -= 530;
                linkLine.TranslationY -= 330;

                linkLine.HorizontalOptions = LayoutOptions.Start;
                linkLine.VerticalOptions = LayoutOptions.Start;

                _main.Children.Add(linkLine);
                linker.Add(linkLine);
            }
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        Compass.Default.ReadingChanged -= CompassChanged;
        Accelerometer.Default.ReadingChanged -= AccelChanged;

        Compass.Default.Stop();
        Accelerometer.Default.Stop();
    }

    private void CompassChanged(object sender, CompassChangedEventArgs e) {
        double heading = e.Reading.HeadingMagneticNorth;
        if (!cachedNorthOffset) {
            cachedNorthOffset = true;
            distanceToNorth = 360 + heading;
        }

        double target = -heading + distanceToNorth;
        double trackedAngle = target;

        if (trackedAngle > 180.0) {
            trackedAngle = Math.Abs(trackedAngle - 180.0);
        }

        double difference = 0;

        if (trackedAngle > lastAngle) {
            difference = trackedAngle - lastAngle;
        }
        else {
            difference = lastAngle - trackedAngle;
        }
        lastAngle = trackedAngle;

        DataLabel.Text = difference.ToString("0.000");

        if (difference > jitterThreshold) {
            // don't rotate
            Persona.RotateToAsync(lastPersonaRot, 150);
            return;
        }

        lastPersonaRot = target;
        Persona.RotateToAsync(target, 150);
    }
    private void AccelChanged(object sender, AccelerometerChangedEventArgs e) {
        var data = e.Reading.Acceleration;
        double magnitude = Math.Sqrt(
            data.X * data.X +
            data.Y * data.Y +
            data.Z * data.Z
            );
        if (magnitude < THRESHOLD) { return; } // only move if over threshold
        double personaRadians = Persona.Rotation * (Math.PI / 180.0);
        double deltaX = magnitude * Math.Sin(personaRadians);
        double deltaY = -magnitude * Math.Cos(personaRadians);

        MapBack.TranslateToAsync(
            MapBack.TranslationX - (deltaX * 30f),
            MapBack.TranslationY - (deltaY * 30f),
            250);
        foreach(View v in reguLinks) {
            v.TranslateToAsync(
                v.TranslationX - (deltaX * 30f),
                v.TranslationY - (deltaY * 30f)
            );
        }
        foreach (View v in safeLinks)
        {
            v.TranslateToAsync(
                v.TranslationX - (deltaX * 30f),
                v.TranslationY - (deltaY * 30f)
            );
        }
    }
}