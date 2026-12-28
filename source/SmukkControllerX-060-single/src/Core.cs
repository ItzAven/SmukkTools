using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace Smukk.ControllerX
{
    public struct Vec
    {
        public double X, Y;
        public Vec(double x, double y) { X = x; Y = y; }
        public double Length { get { return Math.Sqrt(X * X + Y * Y); } }
        public static Vec Zero { get { return new Vec(0, 0); } }
    }

    public enum DeadzoneShape { Radial, Axial, Hybrid, Square }

    [DataContract]
    public sealed class StickSettings
    {
        [DataMember] public bool Enabled = true;
        [DataMember] public DeadzoneShape Shape = DeadzoneShape.Radial;
        [DataMember] public double Deadzone = .08;
        [DataMember] public double Outer = 0;
        [DataMember] public double Anti = 0;
        [DataMember] public double Curve = 1;
        [DataMember] public double Smoothing = 0;
        [DataMember] public bool InvertX;
        [DataMember] public bool InvertY;
        [DataMember] public double CenterX;
        [DataMember] public double CenterY;

        // Advanced values are neutral by default so pre-0.3 profiles retain their feel.
        [DataMember] public double OuterX,OuterY,AxialMix;
        [DataMember] public double XGain=1,YGain=1,CrossWidth=.75,OutputCap=1;
        [DataMember] public double Diagonal,CenterSmoothing,EdgeSmoothingX,EdgeSmoothingY;
        [DataMember] public bool CustomCurve;
        [DataMember] public double CurveX1=.25,CurveX2=.5,CurveX3=.75;
        [DataMember] public double CurveY1=.25,CurveY2=.5,CurveY3=.75;

        [OnDeserializing]
        private void InitDefaults(StreamingContext context)
        {
            // DataContractJsonSerializer skips field initializers for absent old fields.
            Enabled=true;Deadzone=.08;Curve=1;ResetAdvanced();
        }
        public void ResetAdvanced()
        {
            OuterX=OuterY=AxialMix=Diagonal=CenterSmoothing=EdgeSmoothingX=EdgeSmoothingY=0;
            XGain=YGain=OutputCap=1;CrossWidth=.75;CustomCurve=false;ResetCurve();
        }
        public void ResetCurve()
        {
            CurveX1=CurveY1=.25;CurveX2=CurveY2=.5;CurveX3=CurveY3=.75;
        }
        public void SetCurvePoint(int i,double x,double y)
        {
            if(i==0){CurveX1=MathUtil.Clamp(x,.03,CurveX2-.03);CurveY1=MathUtil.Clamp(y,0,CurveY2);}
            else if(i==1){CurveX2=MathUtil.Clamp(x,CurveX1+.03,CurveX3-.03);CurveY2=MathUtil.Clamp(y,CurveY1,CurveY3);}
            else if(i==2){CurveX3=MathUtil.Clamp(x,CurveX2+.03,.97);CurveY3=MathUtil.Clamp(y,CurveY2,1);}
        }

        public StickSettings Clone() { return (StickSettings)MemberwiseClone(); }
        public void Normalize()
        {
            if (!Enum.IsDefined(typeof(DeadzoneShape), Shape)) Shape = DeadzoneShape.Radial;
            Deadzone = MathUtil.Clamp(Deadzone, 0, .45);
            Outer = MathUtil.Clamp(Outer, 0, .35);
            Anti = MathUtil.Clamp(Anti, 0, .50);
            Curve = MathUtil.Clamp(Curve, .4, 3);
            Smoothing = MathUtil.Clamp(Smoothing, 0, .9);
            CenterX = MathUtil.Clamp(CenterX, -.35, .35);
            CenterY = MathUtil.Clamp(CenterY, -.35, .35);
            OuterX=MathUtil.Clamp(OuterX,0,.35);OuterY=MathUtil.Clamp(OuterY,0,.35);
            XGain=MathUtil.Clamp(XGain,.5,1.5);YGain=MathUtil.Clamp(YGain,.5,1.5);
            OutputCap=MathUtil.Clamp(OutputCap,.5,1);AxialMix=MathUtil.Clamp(AxialMix,0,1);
            CrossWidth=MathUtil.Clamp(CrossWidth,0,1.5);Diagonal=MathUtil.Clamp(Diagonal,0,1);
            CenterSmoothing=MathUtil.Clamp(CenterSmoothing,0,.9);EdgeSmoothingX=MathUtil.Clamp(EdgeSmoothingX,0,.9);EdgeSmoothingY=MathUtil.Clamp(EdgeSmoothingY,0,.9);
            CurveX1=MathUtil.Clamp(CurveX1,.03,.91);CurveX2=MathUtil.Clamp(CurveX2,CurveX1+.03,.94);CurveX3=MathUtil.Clamp(CurveX3,CurveX2+.03,.97);
            CurveY1=MathUtil.Clamp(CurveY1,0,1);CurveY2=MathUtil.Clamp(CurveY2,CurveY1,1);CurveY3=MathUtil.Clamp(CurveY3,CurveY2,1);
        }
    }

    [DataContract]
    public sealed class AxisMapping
    {
        [DataMember] public int LX = 0;
        [DataMember] public int LY = 1;
        [DataMember] public int RX = 2;
        [DataMember] public int RY = 3;
        [DataMember] public bool ReverseLY = true;
        [DataMember] public bool ReverseRY = true;
        public AxisMapping Clone() { return (AxisMapping)MemberwiseClone(); }
        public void Normalize()
        {
            LX = Math.Max(0, Math.Min(5, LX)); LY = Math.Max(0, Math.Min(5, LY));
            RX = Math.Max(0, Math.Min(5, RX)); RY = Math.Max(0, Math.Min(5, RY));
        }
    }

    [DataContract]
    public sealed class Profile
    {
        [DataMember] public string Name = "Default";
        [DataMember] public StickSettings Left = new StickSettings();
        [DataMember] public StickSettings Right = new StickSettings();
        [DataMember] public AxisMapping Mapping = new AxisMapping();

        public Profile Clone()
        {
            return new Profile { Name = Name, Left = Left.Clone(), Right = Right.Clone(), Mapping = Mapping.Clone() };
        }
        public void Normalize()
        {
            if (String.IsNullOrWhiteSpace(Name)) Name = "Default";
            if (Name.Length > 60) Name = Name.Substring(0, 60);
            if (Left == null) Left = new StickSettings();
            if (Right == null) Right = new StickSettings();
            if (Mapping == null) Mapping = new AxisMapping();
            Left.Normalize(); Right.Normalize(); Mapping.Normalize();
        }
    }

    [DataContract]
    public sealed class AppState
    {
        [DataMember] public Profile Current = new Profile();
        [DataMember] public List<Profile> Profiles = new List<Profile>();
        [DataMember] public Dictionary<string,string> Links=new Dictionary<string,string>();
        [DataMember] public string DeviceId = "";
        [DataMember] public bool HudEnabled;
        [DataMember] public HudOptions Overlay=new HudOptions();
        [DataMember] public bool ShowAxes;
        [DataMember] public bool GuideSeen;
        [DataMember] public bool SolidUi=true;
        [DataMember] public string Language="en";
        [OnDeserializing]
        private void InitUiDefaults(StreamingContext context){SolidUi=true;Language="en";}
        public void Normalize()
        {
            if(Overlay==null)Overlay=new HudOptions();Overlay.Normalize();
            if (Current == null) Current = new Profile();
            Current.Normalize();
            if (Profiles == null) Profiles = new List<Profile>();
            Profiles.RemoveAll(delegate(Profile p) { return p == null; });
            if (Profiles.Count > 200) Profiles.RemoveRange(200, Profiles.Count - 200);
            foreach (Profile p in Profiles) p.Normalize();
            if(Links==null)Links=new Dictionary<string,string>();
            if (DeviceId == null) DeviceId = "";
            if(Language!="hu")Language="en";
        }
    }

    public static class MathUtil
    {
        public static double Clamp(double x, double lo, double hi)
        {
            if (Double.IsNaN(x) || Double.IsInfinity(x)) return Math.Max(lo, Math.Min(hi, 0));
            return Math.Max(lo, Math.Min(hi, x));
        }
        public static Vec Limit(Vec v)
        {
            return new Vec(Clamp(v.X,-1,1), Clamp(v.Y,-1,1));
        }
        // Visualization only: preserve direction when square/axial values exceed the unit circle.
        public static Vec UnitCircle(Vec v)
        {
            v=Limit(v);
            double length=v.Length;
            return length>1?new Vec(v.X/length,v.Y/length):v;
        }
        public static double Response(double magnitude, StickSettings s)
        {
            double t = Clamp((magnitude - s.Deadzone) / Math.Max(.001, 1 - s.Deadzone - s.Outer), 0, 1);
            if (t <= 0) return 0;
            return s.Anti + (1 - s.Anti) * CurveValue(t,s);
        }
        private static double Segment(double x,double x1,double y1,double x2,double y2)
        {return y1+(y2-y1)*Clamp((x-x1)/Math.Max(.000001,x2-x1),0,1);}
        public static double CurveValue(double t,StickSettings s)
        {
            t=Clamp(t,0,1);
            if(!s.CustomCurve)return Math.Pow(t,s.Curve);
            if(t<=s.CurveX1)return Segment(t,0,0,s.CurveX1,s.CurveY1);
            if(t<=s.CurveX2)return Segment(t,s.CurveX1,s.CurveY1,s.CurveX2,s.CurveY2);
            if(t<=s.CurveX3)return Segment(t,s.CurveX2,s.CurveY2,s.CurveX3,s.CurveY3);
            return Segment(t,s.CurveX3,s.CurveY3,1,1);
        }
        // Independent edge response changes only the outer half of each axis.
        private static double Edge(double value,double amount)
        {
            double m=Math.Abs(value);
            if(amount<=0||m<=.5)return value;
            return Math.Sign(value)*Clamp(.5+.5*(m-.5)/(.5-amount),0,1);
        }
        private static Vec DiagonalStability(Vec v,double amount)
        {
            if(amount<=0||v.Length<1e-8||v.X==0||v.Y==0)return v;
            double angle=Math.Atan2(Math.Abs(v.Y),Math.Abs(v.X)),center=Math.PI/4,band=Math.PI/12;
            double strength=Clamp(1-Math.Abs(angle-center)/band,0,1)*amount;
            double adjusted=angle+(center-angle)*strength,magnitude=v.Length;
            return new Vec(Math.Sign(v.X)*Math.Cos(adjusted)*magnitude,Math.Sign(v.Y)*Math.Sin(adjusted)*magnitude);
        }
        private static double Axis(double x, StickSettings s)
        {
            return Math.Sign(x) * Response(Math.Abs(x), s);
        }
        public static Vec Transform(Vec raw, StickSettings s)
        {
            raw = Limit(raw);
            if (!s.Enabled) return raw;
            // Shift the resting center while preserving both full-scale endpoints.
            double x = (raw.X - s.CenterX) / (raw.X >= s.CenterX ? 1 - s.CenterX : 1 + s.CenterX);
            double y = (raw.Y - s.CenterY) / (raw.Y >= s.CenterY ? 1 - s.CenterY : 1 + s.CenterY);
            Vec v = Limit(new Vec(x,y));
            Vec original=v;
            Vec o;
            if (s.Shape == DeadzoneShape.Axial) o = new Vec(Axis(v.X,s), Axis(v.Y,s));
            else
            {
                if (s.Shape == DeadzoneShape.Hybrid)
                {
                    // A small cross-zone grows with the other axis: easier cardinal aiming.
                    double dx = s.Deadzone * Math.Abs(v.Y) * s.CrossWidth;
                    double dy = s.Deadzone * Math.Abs(v.X) * s.CrossWidth;
                    v = new Vec(Math.Sign(v.X) * Math.Max(0, Math.Abs(v.X)-dx) / (1-dx),
                                Math.Sign(v.Y) * Math.Max(0, Math.Abs(v.Y)-dy) / (1-dy));
                }
                double m = s.Shape == DeadzoneShape.Square ? Math.Max(Math.Abs(v.X),Math.Abs(v.Y)) : v.Length;
                double n = Response(m, s);
                o = m > 1e-10 ? new Vec(v.X * n/m, v.Y * n/m) : Vec.Zero;
            }
            if(s.AxialMix>0&&s.Shape!=DeadzoneShape.Axial)
            {
                Vec axial=new Vec(Axis(original.X,s),Axis(original.Y,s));
                o=new Vec(o.X+(axial.X-o.X)*s.AxialMix,o.Y+(axial.Y-o.Y)*s.AxialMix);
            }
            o=DiagonalStability(o,s.Diagonal);
            o=new Vec(Clamp(Edge(o.X,s.OuterX)*s.XGain,-s.OutputCap,s.OutputCap),
                      Clamp(Edge(o.Y,s.OuterY)*s.YGain,-s.OutputCap,s.OutputCap));
            return Limit(new Vec(s.InvertX ? -o.X : o.X, s.InvertY ? -o.Y : o.Y));
        }
    }

    public sealed class StickFilter
    {
        private Vec last;
        private bool hasLast;
        public void Reset() { hasLast = false; last = Vec.Zero; }
        private static double Alpha(double amount,double seconds)
        {
            if(amount<=0)return 1;
            return 1-Math.Exp(-MathUtil.Clamp(seconds,.001,.1)/Math.Max(.0001,.30*amount*amount));
        }
        public Vec Update(Vec input, StickSettings s, double seconds)
        {
            Vec target=MathUtil.Transform(input,s);
            if(!s.Enabled||!hasLast){last=target;hasLast=true;return target;}
            double center=s.CenterSmoothing*MathUtil.Clamp(1-target.Length/.25,0,1);
            double edgeX=s.EdgeSmoothingX*MathUtil.Clamp((Math.Abs(target.X)-.65)/.35,0,1);
            double edgeY=s.EdgeSmoothingY*MathUtil.Clamp((Math.Abs(target.Y)-.65)/.35,0,1);
            double ax=Alpha(Math.Max(s.Smoothing,Math.Max(center,edgeX)),seconds);
            double ay=Alpha(Math.Max(s.Smoothing,Math.Max(center,edgeY)),seconds);
            last=new Vec(MathUtil.Clamp(last.X+(target.X-last.X)*ax,-s.OutputCap,s.OutputCap),MathUtil.Clamp(last.Y+(target.Y-last.Y)*ay,-s.OutputCap,s.OutputCap));
            if(Math.Abs(last.X)<.0005&&Math.Abs(target.X)<1e-8)last.X=0;
            if(Math.Abs(last.Y)<.0005&&Math.Abs(target.Y)<1e-8)last.Y=0;
            return last;
        }
    }

    // A one-shot, deliberate calibration. Never learns while a game is being played.
    public sealed class CenterSampler
    {
        private int count;
        private Vec mean, m2;
        private double minX=Double.PositiveInfinity, minY=Double.PositiveInfinity;
        private double maxX=Double.NegativeInfinity, maxY=Double.NegativeInfinity;
        private bool invalid;
        public int Count { get { return count; } }
        public void Add(Vec sample)
        {
            if(Double.IsNaN(sample.X)||Double.IsNaN(sample.Y)||Double.IsInfinity(sample.X)||Double.IsInfinity(sample.Y)
                ||Math.Abs(sample.X)>1||Math.Abs(sample.Y)>1){invalid=true;return;}
            count++;
            double dx=sample.X-mean.X,dy=sample.Y-mean.Y;
            mean=new Vec(mean.X+dx/count,mean.Y+dy/count);
            m2=new Vec(m2.X+dx*(sample.X-mean.X),m2.Y+dy*(sample.Y-mean.Y));
            minX=Math.Min(minX,sample.X);maxX=Math.Max(maxX,sample.X);
            minY=Math.Min(minY,sample.Y);maxY=Math.Max(maxY,sample.Y);
        }
        public bool TryGetCenter(out Vec center,out string reason)
        {
            center=Vec.Zero;
            if(invalid||count<25){reason=L.T("Not enough valid samples; try again.");return false;}
            if(maxX-minX>.08||maxY-minY>.08||Math.Sqrt(Math.Max(0,m2.X/(count-1)))>.025
                ||Math.Sqrt(Math.Max(0,m2.Y/(count-1)))>.025)
            {reason=L.T("Stick moved or is unstable; release it and retry.");return false;}
            if(Math.Abs(mean.X)>.35||Math.Abs(mean.Y)>.35)
            {reason=L.T("Center is too far from neutral (max 35% per axis).");return false;}
            center=mean;reason="";return true;
        }
    }

    public static class StateStore
    {
        public static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SmukkTools", "ControllerX");
        public static readonly string FilePath = Path.Combine(Folder, "profiles.json");
        public static string LoadWarning = "";
        private static bool recovering;
        private const long MaxBytes=4L*1024*1024;
        internal static AppState ReadProfile(Stream input)
        {
            if(input.Length>MaxBytes)throw new InvalidDataException(L.T("Profile file is too large."));
            var limits=new DataContractJsonSerializerSettings{MaxItemsInObjectGraph=50000};
            AppState s=(AppState)new DataContractJsonSerializer(typeof(AppState),limits).ReadObject(input);
            if(s==null)throw new InvalidDataException(L.T("Empty profile file."));
            s.Normalize();
            return s;
        }
        internal static void Commit(string temp,string target,bool recovery)
        {
            if(!File.Exists(target)){File.Move(temp,target);return;}
            string backup=recovery?target+".invalid-"+Guid.NewGuid().ToString("N"):target+".bak";
            File.Replace(temp,target,backup,false);
        }
        public static AppState Load()
        {
            if (!File.Exists(FilePath)) return new AppState();
            try
            {
                using (FileStream f = File.OpenRead(FilePath))
                {
                    return ReadProfile(f);
                }
            }
            catch (Exception ex)
            {
                LoadWarning = L.T("Could not read saved profiles: ") + ex.Message;
                // Preserve both the unreadable file and the last known backup on the first successful save.
                recovering=true;
                return new AppState();
            }
        }
        public static void Save(AppState s)
        {
            Directory.CreateDirectory(Folder);
            string temp = FilePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (FileStream f = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    new DataContractJsonSerializer(typeof(AppState)).WriteObject(f,s);
                    if(f.Length>MaxBytes)throw new InvalidDataException(L.T("Profile file is too large."));
                    f.Flush(true);
                }
                Commit(temp,FilePath,recovering);
                recovering=false;
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
    }
}
