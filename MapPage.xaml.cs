using Microsoft.Maui.Controls.Shapes;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Reflection;

namespace UoHavi;

public class MyMapData {
    public string mapId = "";
    public List<FloorData> allFloors = new List<FloorData>();
}
public class FloorData {
    public string floor { get; set; }
    public int[][] points { get; set; }
    public int[][] links { get; set; }
    public int[] safeLinks { get; set; }
    public int[] upDowns { get; set; }
    public string[] udLinks { get; set; }
}

public partial class MapPage : ContentPage
{
    private List<int> reguPath = new List<int>();
    private List<int> safePath = new List<int>();
    private int currentFloor = 0;
    private int currentPoint = 0;
    private int destinationFloor = 2;
    private int destinationPoint = 1;
    private int reguUpDown = 0;
    private int safeUpDown = 0;
    private float THRESHOLD = 1.1f;
    private float moveFactor = 27.5f;
    private double distanceToNorth = 0;
    private double lastAngle = 0.0;
    private double lastPersonaRot = 0.0;
    private double jitterThreshold = 4.0;
    private bool changingFloors = false;
    private bool rotationLocked = true;
    private bool cachedNorthOffset = false;
    bool usingSafeMode = false; // accessibility paths

    Color reguPathColour = Color.FromArgb("#D7F77C"); // normal path colour
    Color safePathColour = Color.FromArgb("#3859FF"); // colour for accessibility paths

    private List<View> reguLinks = new List<View>();
    private List<View> safeLinks = new List<View>();

    private MyMapData map;

	public MapPage(string targetMap, int startPoint, int startFloor) {
		InitializeComponent();

        currentPoint = startPoint;
        currentFloor = startFloor;

        LoadMapData(targetMap);

        // start monitoring
        /*if (Compass.Default.IsSupported) {
            Compass.Default.ReadingChanged += CompassChanged;
            Compass.Default.Start(SensorSpeed.Game);
        }*/
        if (Gyroscope.Default.IsSupported) {
            Gyroscope.Default.ReadingChanged += GyroChanged;
            Gyroscope.Default.Start(SensorSpeed.Game);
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
    private async void OnFloorButtonClick(object? sender, EventArgs e) {
        changingFloors = !changingFloors;
        FloorSwapLabel.IsVisible = changingFloors;

        if (changingFloors) {
            FloorSwapButton.Source = "img_floor_button_on";
        }
        else {
            FloorSwapButton.Source = "img_floor_button_off";
            
            // last point, aka stairs
            if (usingSafeMode) {
                currentPoint = safePath[safePath.Count - 1];
            }
            else {
                currentPoint = reguPath[reguPath.Count - 1]; 
            }

            int udlAsPoint = 0;
            int curUpDown = reguUpDown;

            if (usingSafeMode) {
                curUpDown = safeUpDown;
            }
            for (int i = 0; i < map.allFloors[currentFloor].udLinks.Length; i++) {
                string[] udl = map.allFloors[currentFloor].udLinks[i].Split(':');
                if (int.Parse(udl[1]) == curUpDown) {
                    udlAsPoint = curUpDown;
                    break;
                }
            }

            currentPoint = udlAsPoint;
            currentFloor -= 1;
            RedrawMap();
        }
    }

    private async void OnRotLockButtonClick(object? sender, EventArgs e)
    {
        rotationLocked = !rotationLocked;

        if (rotationLocked)
        {
            RotLockButton.Source = "img_lock_button_on";
        }
        else
        {
            RotLockButton.Source = "img_lock_button_off";
        }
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

        MapBack.Source = $"img_{mapName}_floor{currentFloor}.png";

        string content = await r.ReadToEndAsync();
        map = JsonConvert.DeserializeObject<MyMapData>(content);

        MapBack.TranslationX = map.allFloors[currentFloor].points[currentPoint][0];
        MapBack.TranslationY = map.allFloors[currentFloor].points[currentPoint][1];

        reguPath = MapOutPath(map.allFloors[currentFloor], false);
        safePath = MapOutPath(map.allFloors[currentFloor], true);

        DataLabel.Text = "reguPath: ";
        foreach (int p in reguPath)
        {
            DataLabel.Text += $"{p}, ";
        }
        DataLabel.Text += "\nsafePath: ";
        foreach (int p in safePath)
        {
            DataLabel.Text += $"{p}, ";
        }

        DrawLinks(map.allFloors[currentFloor], reguPath, reguLinks, reguPathColour, true);
        DrawLinks(map.allFloors[currentFloor], safePath, safeLinks, safePathColour, true);

        // hide safe mode path by default
        TogglePathVisibility(safeLinks, usingSafeMode);

        // draw pin at end
        Pin.TranslationX = map.allFloors[currentFloor].points[destinationPoint][0] * -1;
        Pin.TranslationY = map.allFloors[currentFloor].points[destinationPoint][1] * -1;

        Pin.IsVisible = currentFloor == destinationFloor;
    }

    private void RedrawMap() {
        MapBack.Source = $"img_{map.mapId}_floor{currentFloor}";

        // snap map to nearest current point
        MapBack.TranslationX = map.allFloors[currentFloor].points[currentPoint][0];
        MapBack.TranslationY = map.allFloors[currentFloor].points[currentPoint][1];

        // redo pathing
        reguPath.Clear();
        safePath.Clear();

        // redraw links
        foreach(View v in reguLinks) {
            _main.Children.Remove(v);
        }
        foreach(View v in safeLinks) {
            _main.Children.Remove(v);
        }

        reguPath = MapOutPath(map.allFloors[currentFloor], false);
        safePath = MapOutPath(map.allFloors[currentFloor], true);

        DataLabel.Text = "reguPath: ";
        foreach (int p in reguPath)
        {
            DataLabel.Text += $"{p}, ";
        }
        DataLabel.Text += "\nsafePath: ";
        foreach (int p in safePath)
        {
            DataLabel.Text += $"{p}, ";
        }

        DrawLinks(map.allFloors[currentFloor], reguPath, reguLinks, reguPathColour, true);
        DrawLinks(map.allFloors[currentFloor], safePath, safeLinks, safePathColour, true);

        TogglePathVisibility(safeLinks, usingSafeMode);

        // draw pin at end
        int sdX = map.allFloors[currentFloor].points[currentPoint][0];
        int sdY = map.allFloors[currentFloor].points[currentPoint][1];

        int edX = map.allFloors[currentFloor].points[destinationPoint][0];
        int edY = map.allFloors[currentFloor].points[destinationPoint][1];

        Pin.TranslationX = sdX - edX;
        Pin.TranslationY = sdY - edY;
        //Pin.TranslationY += map.allFloors[currentFloor].points[currentPoint][1];

        DataLabel.Text += $"\n\nPinX: {Pin.TranslationX}, PinY: {Pin.TranslationY}";

        Pin.IsVisible = currentFloor == destinationFloor;
    }

    private List<int> MapOutPath(FloorData floor, bool findSafestWay) {
        List<int> newPath = new List<int>();
        bool foundIt = false;
        int pointer = currentPoint;

        newPath.Add(pointer);

        while (!foundIt) {
            for (int i = 0; i < floor.links[pointer].Length; i++)
            {
                if (findSafestWay && !floor.safeLinks.Contains(floor.links[pointer][i])) { continue; } // not the safest route.
                
                if (newPath.Contains(floor.links[pointer][i])) { continue; } // don't add already existing points to self
                newPath.Add(floor.links[pointer][i]);

                if (currentFloor != destinationFloor)
                {
                    // look for nearest updown
                    if (floor.upDowns.Contains(floor.links[pointer][i]))
                    {
                        foundIt = true;
                        if (findSafestWay) {
                            safeUpDown = floor.links[pointer][i];
                        }
                        else {
                            reguUpDown = floor.links[pointer][i];
                        }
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

            pointer++;
            if (pointer > floor.links.Length - 1) { pointer = 0; }
        }

        return newPath;
    }

    private void DrawLinks(FloorData floor, List<int> floorPath, List<View> linker, Color pathColour, bool firstTime) {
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

                //map.allFloors[currentFloor].points[currentPoint][0]
                if (firstTime) {
                    linkLine.TranslationX = map.allFloors[currentFloor].points[currentPoint][0];
                    linkLine.TranslationY = map.allFloors[currentFloor].points[currentPoint][1];
                }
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
        //Compass.Default.ReadingChanged -= CompassChanged;
        Gyroscope.Default.ReadingChanged -= GyroChanged;
        Accelerometer.Default.ReadingChanged -= AccelChanged;

        //Compass.Default.Stop();
        Gyroscope.Default.Stop();
        Accelerometer.Default.Stop();
    }

    private void CompassChanged(object sender, CompassChangedEventArgs e) {
        if (rotationLocked) { return; } // don't rotate if locked
        double heading = e.Reading.HeadingMagneticNorth;
        if (!cachedNorthOffset) {
            cachedNorthOffset = true;
            distanceToNorth = 360 + heading;
        }

        double target = heading - distanceToNorth;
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

        if (difference > jitterThreshold) {
            // don't rotate
            Persona.Rotation = lastPersonaRot;
            return;
        }

        lastPersonaRot = target;
        Persona.RotateToAsync(target, 150);
    }

    private void GyroChanged(object sender, GyroscopeChangedEventArgs e) {
        if (rotationLocked) { return; }
        double rot = e.Reading.AngularVelocity.Z;
        Persona.Rotation -= rot * 1.15f;
    }

    private void AccelChanged(object sender, AccelerometerChangedEventArgs e) {
        if (changingFloors || rotationLocked) { return; } // don't update position on floor changing!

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
            MapBack.TranslationX - (deltaX * moveFactor),
            MapBack.TranslationY - (deltaY * moveFactor)
            );
        Pin.TranslateToAsync(
            Pin.TranslationX - (deltaX * moveFactor),
            Pin.TranslationY - (deltaY * moveFactor)
        );
        foreach (View v in reguLinks) {
            v.TranslateToAsync(
                v.TranslationX - (deltaX * moveFactor),
                v.TranslationY - (deltaY * moveFactor)
            );
        }
        foreach (View v in safeLinks)
        {
            v.TranslateToAsync(
                v.TranslationX - (deltaX * moveFactor),
                v.TranslationY - (deltaY * moveFactor)
            );
        }
    }
}