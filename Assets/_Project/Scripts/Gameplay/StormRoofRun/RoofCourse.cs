using System;
using UnityEngine;
using Random = System.Random;

namespace StormRoofRun
{
    [Serializable]
    public sealed class RunRules
    {
        public int target = 1200, nail = 70, roof = 60, hop = 20, bump = 100, fall = 200, miss = 150;
        public float limit = 150, distanceRate = 8;
    }

    public enum Hazard { None, Chimney, Vent, Tiles, Plank, Lid, Tarp, Gap, Repair }

    // A bounded course doubles as the pool. Draw and simulation read the same distances.
    public sealed class RoofEvent
    {
        public Hazard type;
        public float start, length;
        public int lane, variant, count;
        public readonly int[] hits = new int[4], required = new int[4];
        public float End => start + length;
        public bool Done;
        public int Left
        {
            get
            {
                int left = 0;
                for (int i=0; i<count; i++) if (hits[i]>0) left++;
                return left;
            }
        }
        public float Window(bool longer)
        {
            int sum = 0;
            for (int i=0; i<count; i++) sum += required[i];
            return Mathf.Min(8, 1 + .45f * sum) * (longer ? 1.5f : 1);
        }
        public float Position(float distance) => type == Hazard.Lid
            ? start + Mathf.Clamp((start-distance)*.18f, -1, 4) : start;
    }

    public sealed class RoofCourse
    {
        public const float Tutorial = 186.667f;
        public const float FirstGap=2.6f, RepairSpeed=.2f;
        public const int MinTaps=2, MaxTaps=4;
        public readonly RoofEvent[] events = new RoofEvent[192];
        public int count, eligible;
        public static float Speed(float time) => Mathf.Lerp(9,13,time/120);
        public static float RepairTravel(float window) => window*RepairSpeed*Speed(120);
        public static float Length(float window) => Mathf.Max(24, RepairTravel(window) + 14);
        public RoofCourse()
        {
            for (int i=0;i<events.Length;i++) events[i]=new RoofEvent();
        }
        RoofEvent Add(Hazard type, float at, int lane=0, float length=0)
        {
            var e=events[count++];
            e.type=type; e.start=at; e.length=length; e.lane=lane;
            e.Done=false; e.count=0;
            return e;
        }
        public void Generate(int seed)
        {
            count=eligible=0;
            var rng=new Random(seed);
            Add(Hazard.Chimney,65);
            Add(Hazard.Gap,128,0,FirstGap);
            // Random phase with bounded drift keeps runs reproducible without long dry spells.
            double credit=rng.NextDouble();
            int previous=-1;
            for (float z=Tutorial;z<2050;z+=44)
            {
                eligible++;
                credit+=Mathf.Lerp(.35f,.5f,(z-Tutorial)/950);
                if (credit>=1)
                {
                    credit--;
                    var e=Add(Hazard.Repair,z+4);
                    e.variant=(previous+rng.Next(1,3))%3;
                    previous=e.variant;
                    e.count=rng.Next(2,5);
                    e.lane=rng.Next(3);
                    for (int i=0;i<e.count;i++) e.hits[i]=e.required[i]=rng.Next(MinTaps,MaxTaps+1);
                    // Reserve the long option even if it is enabled in a later pause.
                    e.length=Length(e.Window(true))-8;
                    z+=Mathf.Max(0,e.length+8+8-44);
                }
                else
                {
                    if (rng.NextDouble()<.86)
                        Add((Hazard)rng.Next(1,7),z+10,rng.Next(-1,2));
                    if (rng.NextDouble()<.38)
                        Add(Hazard.Gap,z+29,0,2.6f+1.25f*(float)rng.NextDouble());
                    else if (rng.NextDouble()<.68)
                        Add((Hazard)rng.Next(1,7),z+28,rng.Next(-1,2));
                }
            }
        }
    }
}
