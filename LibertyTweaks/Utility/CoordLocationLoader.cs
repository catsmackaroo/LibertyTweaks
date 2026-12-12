using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;

public static class CoordLocationLoader
{
    public static List<CoordLocation> LoadFromFile(
        string filePath,
        Action<string> log = null)
    {
        var coordLocations = new List<CoordLocation>();

        try
        {
            if (!File.Exists(filePath))
            {
                log?.Invoke($"File not found: {filePath}");
                return coordLocations;
            }

            using (StreamReader reader = new StreamReader(filePath))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    string[] parts = line.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 3)
                    {
                        float heading = 0f;
                        if (float.TryParse(parts[0], out float x) &&
                            float.TryParse(parts[1], out float y) &&
                            float.TryParse(parts[2], out float z))
                        {
                            if (parts.Length >= 4)
                                float.TryParse(parts[3], out heading); // optional heading

                            coordLocations.Add(new CoordLocation(x, y, z, heading));
                        }
                        else
                        {
                            log?.Invoke($"Error parsing line: {line}. Skipping...");
                        }
                    }
                    else
                    {
                        log?.Invoke($"Invalid line format: {line}. Skipping...");
                    }
                }

            }
        }
        catch (Exception ex)
        {
            log?.Invoke($"Error loading coordinates from file: {ex.Message}");
        }

        return coordLocations;
    }

    public static CoordLocation GetNearestLocation(Vector3 position, List<CoordLocation> locations)
    {
        CoordLocation nearestLocation = null;
        float minDistance = float.MaxValue;

        foreach (var location in locations)
        {
            float distance = CalculateDistance(position.X, position.Y, position.Z, location.X, location.Y, location.Z);
            if (distance < minDistance)
            {
                minDistance = distance;
                nearestLocation = location;
            }
        }

        return nearestLocation;
    }

    private static float CalculateDistance(float x1, float y1, float z1, float x2, float y2, float z2)
    {
        return (float)Math.Sqrt(Math.Pow(x2 - x1, 2) + Math.Pow(y2 - y1, 2) + Math.Pow(z2 - z1, 2));
    }
}

public class CoordLocation
{
    public float X { get; }
    public float Y { get; }
    public float Z { get; }
    public float Heading { get; }

    public CoordLocation(float x, float y, float z, float heading)
    {
        X = x;
        Y = y;
        Z = z;
        Heading = heading;
    }

    public override string ToString()
    {
        return $"X={X}, Y={Y}, Z={Z}, Heading={Heading}";
    }

    public Vector3 ToVector3()
    {
        return new Vector3(X, Y, Z);
    }
}
