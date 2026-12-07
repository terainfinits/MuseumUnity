using System;
using UnityEngine;

[Serializable]
public sealed class MuseumData
{
    public BoundsXZ yard;
    public Room[] rooms, floors;
    public Exhibit[] items;
    public BoundsXZ[] colliders;
    public PointLight[] pointLights;
    public Shot[] views;
    public Track[] tracks;
    public MapLabel[] mapLabels;
    public string musicCredit;
    public float[] talk;
    public float[] water;
    public int maxScore;

    public static Vector3 Position(float[] xyz) => new(xyz[0], xyz[1], -xyz[2]);

    [Serializable]
    public class BoundsXZ
    {
        public float minX, maxX, minZ, maxZ;
        public int mode;

        public bool Contains(Vector3 p, float padding) =>
            p.x > minX - padding && p.x < maxX + padding &&
            -p.z > minZ - padding && -p.z < maxZ + padding;
    }

    [Serializable]
    public class Room
    {
        public float[] x, z;
        public string floor;
        public RoomInfo info;
        public bool Contains(Vector3 p) => p.x >= x[0] && p.x <= x[1] && -p.z >= z[0] && -p.z <= z[1];
    }

    [Serializable]
    public class RoomInfo
    {
        public string id, title, subtitle, description, achievement;
    }

    [Serializable]
    public class Exhibit
    {
        public string id, nama, asal, periode, bahan, deskripsi, seniman;
        public string[] sumber;
        public bool sekunder, kuis;
        public float[] focus, direction, hitSize, koordinat;
        public float radius;
        public InspectView inspect;
    }

    [Serializable]
    public class InspectView { public float elevation, distance; }

    [Serializable]
    public class PointLight
    {
        public float[] position;
        public int color;
        public float intensity, range;
        public Color Tint => new Color32((byte)(color >> 16), (byte)(color >> 8), (byte)color, 255);
    }

    [Serializable]
    public class Track { public string file, judul; }

    [Serializable]
    public class MapLabel
    {
        public string name;
        public float latitude, longitude, minZoom;
        public bool city;
    }

    [Serializable]
    public class Shot
    {
        public string name;
        public float[] eye, target;
        public float fov, aspect;
    }
}

