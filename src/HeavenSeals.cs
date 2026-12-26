using System;

namespace FlyingSwordTrail
{
    internal sealed partial class HeavenScene
    {
        private SealPainter sealPainter;

        private void DrawSeals(double e)
        {
            if (sealPainter == null) sealPainter = new SealPainter(this);
            sealPainter.Draw(e);
        }

        private sealed class SealPainter
        {
            private const int Ink = 0xff9d38, Warm = 0xffde91, Cyan = 0x48ffdb, Mint = 0x92ffcc;
            private const int Honey = 0xffc559, Bright = 0xffefc6, Mist = 0x98d8ff, SkyGold = 0xffac50;
            private readonly HeavenScene scene;
            private double t, flash, pixels, dist, aim, skyLight, skyFlash;
            private Point right, eye, vertical;

            public SealPainter(HeavenScene owner) { scene = owner; }

            private struct Point
            {
                public double X, Y, Z;
                public Point(double x, double y, double z) { X = x; Y = y; Z = z; }
                public static Point operator +(Point a, Point b) { return new Point(a.X+b.X, a.Y+b.Y, a.Z+b.Z); }
                public static Point operator -(Point a, Point b) { return new Point(a.X-b.X, a.Y-b.Y, a.Z-b.Z); }
                public static Point operator *(Point a, double k) { return new Point(a.X*k, a.Y*k, a.Z*k); }
                public double Length { get { return Math.Sqrt(X*X+Y*Y+Z*Z); } }
                public Point Unit { get { return this * (1 / Math.Max(1e-9, Length)); } }
            }

            private static Point Cross(Point a, Point b)
            {
                return new Point(a.Y*b.Z-a.Z*b.Y, a.Z*b.X-a.X*b.Z, a.X*b.Y-a.Y*b.X);
            }

            private static Point P(double a, double r, double y)
            {
                return new Point(r*Math.Sin(a), y, r*Math.Cos(a));
            }

            private static double Sq(double x) { return x*x; }
            // The spell sequence has its own seeds, separate from the lake particles.
            private static double Random(double x) { return Frac(Math.Sin(x*71.13+322.7)*17311.8181); }
            private static double Seq(double i, double k) { return Random(i*1.87777+k*4.241); }

            public void Draw(double time)
            {
                t = time;
                flash = scene.Flash;
                pixels = scene.Pen(1);
                right = new Point(scene.Right.X, 0, scene.Right.Y);
                eye = new Point(scene.Depth(1,0,0), scene.Depth(0,1,0), scene.Depth(0,0,1));
                vertical = Cross(eye, right);
                dist = scene._lens;
                aim = scene._focus;
                if (flash > .002) Sky();
                Wind();
                Scriptures();
                Thunder();
                Wheel();
                Spine();
            }

            private struct Mark
            {
                public V Pos;
                public double Front, Width, Energy;
                public Mark(V pos, double front, double width, double energy)
                {
                    Pos = pos; Front = front; Width = width; Energy = energy;
                }
            }

            private double Facing(Point p) { return p.X*eye.X+p.Z*eye.Z; }
            private double Scale(Point p)
            {
                return pixels/(1-(Facing(p)+(p.Y-aim)*eye.Y)/dist);
            }

            private Mark At(Point p, double w, double power)
            {
                return new Mark(scene.Project(p.X,p.Y,p.Z), Facing(p), Scale(p)*w, power);
            }

            // Compare with the blade at the same height, even when looking down into the wheel.
            private void Stroke(Mark a, Mark b, int color)
            {
                double w = (a.Width+b.Width)*.5;
                double e = (a.Energy+b.Energy)*.5*Math.Min(1,w/.63);
                if (e < .026) return;
                scene.Line(a.Front+b.Front > .14 ? 52 : 41, a.Pos, b.Pos, Math.Max(1.02,w*1.22), color,
                    Math.Min(2.3,e*(.83+1.54/(1+3.5*e))));
            }

            private readonly Mark[] brush = new Mark[256], hair = new Mark[64];

            // Project a shared edge at each sample. Overlapping line caps leave bright ticks in close-up.
            private void Ribbon(Mark[] path, int n, int color)
            {
                if (n < 2) return;
                double row = (2*Hue(color)+1.5)*.5/Hues.Length, dv = .465*.5/Hues.Length;
                double min = Math.Max(1.4,.9/scene._sx);
                Mark a = path[0];
                V rim = (path[1].Pos-a.Pos).Unit.Perp*Math.Max(min,1.89*a.Width);
                for (int i = 1; i < n; i++)
                {
                    Mark b = path[i];
                    V side = (path[Math.Min(i+1,n-1)].Pos-a.Pos).Unit.Perp*Math.Max(min,1.89*b.Width);
                    double e = (a.Energy+b.Energy)*.5*Math.Min(1,(a.Width+b.Width)/1.26);
                    if (e >= .026)
                    {
                        e *= .83+1.54/(1+3.5*e);
                        double u = (Math.Min(Shades,(int)(Math.Sqrt(e)*10+.5))-.5)/Shades;
                        scene.Quad(a.Front+b.Front > .14 ? 52 : 41,scene._art.Light,
                            a.Pos-rim,b.Pos-side,b.Pos+side,a.Pos+rim,1,1,
                            u-.10/Shades,row-dv,u+.10/Shades,row+dv);
                    }
                    a = b;
                    rim = side;
                }
            }

            private void Join(ref Mark prev, Point p, double w, int color, double e, bool first)
            {
                Mark next = At(p,w,e);
                if (!first) Stroke(prev,next,color);
                prev = next;
            }

            private void Spot(Mark p, double rx, double ry, int color, double energy)
            {
                energy *= Math.Min(1,rx/1.1)*Math.Min(1,ry/1.1);
                if (energy < .013) return;
                scene.Glow(p.Front > .07 ? 53 : 42, p.Pos, Math.Max(1.1,rx), color,
                    Math.Min(3,energy), Math.Max(1.1,ry));
            }

            // A shared, elongated halo preserves the nib and costs one quad for the whole stroke.
            private void Bloom(Mark a, Mark b, double radius, int color, double energy)
            {
                if (energy < .012) return;
                V d = b.Pos-a.Pos;
                scene.Glow(a.Front+b.Front > .14 ? 51 : 40,(a.Pos+b.Pos)*.5,
                    d.Length*.92+radius*.65,color,Math.Min(3,energy),radius,Math.Atan2(d.Y,d.X));
            }

            private void Star(Point p, double r, int color, double energy, double ry = 0)
            {
                if (energy < .013) return;
                double k = Scale(p)*(1.8+1.25*Step(.08,.012,r));
                Spot(At(p,0,0),r*k,(ry > 0 ? ry : r)*k,color,energy);
            }

            private void Glint(Point p, double r, int color, double e)
            {
                if (e < .004) return;
                Mark m = At(p,0,0);
                r *= Scale(p)*1.8;
                Spot(m,.137*r,.137*r,Bright,4*e);
                Spot(m,r*1.25,r*1.25,color,.50*e);
                Spot(m,1.33*r,.025*r,color,1.27*e);
                Spot(m,.022*r,.72*r,color,1.76*e);
            }

            private void Arc(double a, double span, double r, double y, double w, int color,
                double e, double part = 1, double wave = 0, double phase = 0)
            {
                if (part <= 0 || e < .018) return;
                int n = (int)Math.Ceiling((4+span*(r > 2 ? 10 : 6))*part);
                Mark prev = new Mark();
                bool close = t < 4.3;
                if (close) n *= 2;
                for (int i = 0; i <= n; i++)
                {
                    double u = part*i/n;
                    Point p = P(a+span*u,r+wave*Math.Sin(Tau*u+phase),y+.46*wave*Math.Sin(Pi*u+phase));
                    double width = w*(.018+.982*Math.Pow(Math.Sin(Pi*u),.65));
                    double light = e*(.82+.18*Math.Sin(u*9+phase));
                    if (close) brush[i] = At(p,width,light);
                    else Join(ref prev,p,width,color,light,i == 0);
                }
                if (close) Ribbon(brush,n+1,color);
            }

            private void Flight(double a, double r, double h, double angle, double y, double to,
                double progress, int color, double e, double salt)
            {
                if (progress <= 0 || progress >= 1.39) return;
                double head = Clamp(progress), power = e*Step(1.39,.97,progress);
                Mark prev = new Mark();
                Point p = new Point();
                for (int i = 0; i <= 5; i++)
                {
                    double u = Mix(Math.Max(0,progress-.45),head,i*.2);
                    p = P(a+angle*u,Mix(r,to,u),Mix(h,y,u)+Math.Sin(Pi*u)*.22*Math.Cos(salt));
                    Join(ref prev,p,.0075*Step(head-.4,head,u),color,power,i == 0);
                }
                Star(p,.022,color,power*1.65);
                Star(p,.124,color,power*.51*Step(.89,1,progress),.28);
            }

            // The last visible sample always survives simplification so the nib follows the original clock.
            private void Glyph(int id, Point center, Point across, Point up, int color, double e, double progress,
                double error, double sway = 0, double phase = 0, double frequency = 4, bool sky = false)
            {
                if (progress <= 0 || e < .012) return;
                double[] data = SealGlyphs[id];
                double pen = (data.Length*.25-1)*progress;
                int last = (int)Math.Ceiling(pen)*4;
                double size = across.Length;
                bool writing = sway != 0 && progress < 1;
                bool close = t < 4.3 && size > .3;
                int count = 0;
                Mark prev = new Mark();
                for (int i = 0; i <= last; i += 4)
                {
                    double keep = data[i+3];
                    if (keep >= 0 && keep < error && i < last) continue;
                    double x = data[i], y = data[i+1], w = data[i+2];
                    // Interpolate up to the brush tip, never across a pen lift.
                    if (i == last && keep >= 0)
                    {
                        double back = i*.25-pen;
                        x = Mix(x,data[i-4],back);
                        y = Mix(y,data[i-3],back);
                        w = Mix(w,data[i-2],back);
                    }
                    double wet = writing ? Step(11,0,pen-i*.25)*Step(1,.95,progress) : 0;
                    if (sway != 0) x += sway*Math.Sin(frequency*y+phase);
                    Point p = center+across*x+up*y;
                    Mark m;
                    if (sky)
                    {
                        V q = SkyPoint(p.X,p.Y);
                        double k = 1/(1-.152*p.Y);
                        m = new Mark(scene.Plane(q.X,q.Y),-7,Math.Min(.037*pixels/(1+7/dist),
                            w*size*k*1080/11),e);
                    }
                    else m = At(p,Math.Max(.00165,Math.Min(.037,w*size))*(1+.53*wet),e*(1+.62*wet));
                    if (close)
                    {
                        if (keep < 0) { Ribbon(brush,count,color); count = 0; }
                        brush[count++] = m;
                    }
                    else if (keep >= 0) Stroke(prev,m,color);
                    prev = m;
                }
                if (close) Ribbon(brush,count,color);
                if (progress < 1)
                {
                    double k = pixels*1.8*(sky ? 1/(1+7/dist) : 1);
                    double power = e*Step(1,.94,progress);
                    Spot(prev,.033*k,.033*k,Warm,power*2.2);
                    Spot(prev,.135*k,.135*k,color,power*(writing ? .66 : .23));
                    if (writing) Spot(prev,.22*k,.009*k,Bright,power*.83);
                }
            }

            private void Wind()
            {
                double inrush = Range(1,2.95,3.99,4.84,t), sparks = Range(4.5,5.89,7.64,8.59,t);
                double light = (.23+.79*Step(.63,2.5,t)+sparks)*Step(12.77,11.71,t);
                if (light <= 0) return;
                for (int i = 0; i < 720; i++)
                {
                    double s = Seq(i,4), s4 = Sq(s*s);
                    double u = Frac(Seq(i,3)+t*(.046+.056*Seq(i,5)));
                    double e = (.08+.85*s4*s*s)*Step(0,.25,u)*Step(1,.76,u)*light;
                    double r = .002+.013*s4;
                    if (e*Math.Min(1,r*r*30000*(1+sparks)) < .022) continue;
                    double a = Seq(i,0)*Tau+t*(.035+Seq(i,1)*.21);
                    Point p = P(a,1.1+Seq(i,2)*5.4,11*u-.41+Math.Sin(t+i*52)*.13);
                    int color = Seq(i,8) < .3 ? Cyan : Ink;
                    Star(p,r*1.17,color,e*1.16,r*1.17*(1+.38*sparks));
                    if (s > .935) Star(p,.112,color == Ink ? Amber : Cyan,e*.24);
                }
                if (inrush <= 0) return;
                for (int i = 0; i < 154; i++)
                {
                    double q = Frac(Seq(i,1)+.684*t), a = Tau*Seq(i,9)+q*.71, y = Seq(i,0);
                    double gain = Math.Sin(Pi*q)*inrush*(.09+.7*Seq(i,3));
                    int color = Random(i) < .75 ? Cyan : Warm;
                    Point p = new Point();
                    Mark prev = new Mark();
                    for (int j = i < 58 ? 0 : 5; j <= 5; j++)
                    {
                        double u = Mix(Math.Max(0,q-.15),q,j*.2);
                        p = P(a+.57*(u-q),Mix(5.92,.18,u),6.2+(1-u)*((y-.5)*6.64+.39*Math.Sin(3*a+12*u)));
                        if (i < 58) Join(ref prev,p,.0051*Step(q-.146,q,u),color,gain,j == 0);
                    }
                    Star(p,.009+.017*Random(i),color,gain*1.8);
                }
            }

            private void Scriptures()
            {
                if (t <= .38 || t >= 11.49) return;
                double curl = Step(3.25,4.11,t), fade = Step(10.38,11.49,t);
                double energy = (1-.71*Step(3.79,4.63,t)-.21*Step(7.57,9.22,t))*(1-fade);
                double holding = Math.Max(0,Math.Min(.74,t-10.04));
                double start = -1.31+.54*t-.34*Math.Max(0,t-3.24)+curl*.35+.8*fade-.2*holding;
                double r = (.81+2.61*Step(.42,2.11,t))*(1-.26*curl)*(1-.89*fade);
                double y = 6.16+.045*Math.Sin(t*2.24)-3.71*fade;
                if (t < 2.04)
                {
                    double h = Step(.38,.617,t)*energy, spread = Step(.36,1.43,t);
                    Point p = new Point();
                    int n = (int)Math.Ceiling(60*spread);
                    for (int j = 0; j <= n; j++)
                    {
                        double u = spread*j/n;
                        p = P(.11-4.1*u+Math.Sin(u*6.3)*.44,Mix(.17,r,u),6.63-.37*u+.14*Math.Sin(2*Tau*u));
                        brush[j] = At(p,.007+.024*Math.Sin(Pi*u),h*2.26*Step(2.04,1.32,t));
                    }
                    Ribbon(brush,n+1,Mint);
                    Glint(p,.36,Cyan,h*Step(1.7,1.17,t));
                }
                for (int i = 0; i < 8; i++)
                {
                    double a = start+i*Pi/4, age = t-.664-.131*i;
                    double born = Step(0,.7,age), s = Step(0,.39,age)*energy;
                    if (s <= 0) continue;
                    double stagger = Math.Sin(2.5*t+.8*i)*.156, yy = y+stagger;
                    Point radial = P(a,1,0), tangent = P(a+Pi/2,1,0);
                    double near = Clamp(Facing(radial)*.5+.5);
                    // Preserve the silhouette as a foreground glyph crosses the guard.
                    double clear = Step(.18,.93,r*Math.Abs(radial.X*right.X+radial.Z*right.Z));
                    double power = s*(.146+near*.78)*(.31+.69*clear)*(1+.23*Pulse(3.065,.21,t));
                    bool major = i%2 == 0;
                    double size = (major ? .685 : .536)*(1-.33*curl)*(1-.64*fade);
                    double turned = tangent.X*right.X+tangent.Z*right.Z;
                    Point axis = (tangent*(.47*turned)+right*.53).Unit*size;
                    Point center = P(a,r+.32*(1-born),yy+.17*size), up = P(a,(.12+.41*curl)*size,size);
                    double phase = t*3+i;
                    Glyph(major ? (i == 2 ? 0 : i == 6 ? 4 : 8) : i,center,axis,up,major ? Warm : Mint,
                        1.45*power*(.74+.26*Math.Abs(turned)),Step(.01,1.035,age),
                        .008+.027*curl+.022*fade,.041,phase);
                    double knot = power*Step(.59,1.16,age);
                    Glint(center-up*.95+axis*(.041*Math.Sin(phase-3.8)),.139,Cyan,knot*.93);
                    Bloom(At(center-up*.65,0,0),At(center+up*.7,0,0),size*pixels*1.64,major ? Warm : Cyan,power*.36);
                    Star(center,1.02,Cyan,power*.18);
                    Star(center+up*.59,.38,major ? Warm : Mint,power*.19);
                    Bloom(At(P(a-.48,r,yy),0,0),At(P(a+.48,r,yy),0,0),size*pixels*1.49,Cyan,power*.135);
                    Star(center-up*.56,.36,major ? Warm : Mint,power*.22);
                    double f = Step(.16,.925,age);
                    int count = (int)Math.Ceiling(f*(15-8*curl-2*fade));
                    for (int d = -1; d <= 1 && count > 0; d += 2)
                    {
                        Mark tail = new Mark(), gold = new Mark();
                        for (int j = 0; j <= count; j++)
                        {
                            double u = f*j/count, sn = Math.Sin(Pi*u), wave = Math.Sin(Tau*u);
                            Point p = P(a+d*(.173+.21*u+.067*wave),r*(1-.65*u)+.16*Math.Sin(u*6.28),
                                y+.03-.24*sn+stagger*(1-u));
                            Join(ref tail,p,.013*Math.Pow(sn,.78),Cyan,power*1.23,j == 0);
                            p = P(a+d*(.38*Math.Pow(u,.94)+.036*wave),r*(1-.27*u),yy-.47+.36*u);
                            Join(ref gold,p,.014*sn,Ink,power*1.15,j == 0);
                        }
                    }
                    // The long cloud stroke rolls back into the upper stroke of each seal.
                    if (curl < 1 && count > 0)
                    {
                        double side = major ? 1 : -1;
                        int n = (int)Math.Ceiling(f*(32+32*near));
                        for (int j = 0; j <= n; j++)
                        {
                            double u = f*j/n, b = 8.44*u, v = 1-.87*u;
                            Point p = center+axis*(side*(.89-.97*v*Math.Cos(b)-.21*u))
                                +up*(.66+.43*v*Math.Sin(b)+.31*Math.Sin(Pi*u)-.27*u)+radial*(.11*u);
                            brush[j] = At(p,.026*Sq(Math.Sin(Pi*u))+.006*v,power*1.14*(1-curl));
                        }
                        Ribbon(brush,n+1,Mint);
                    }
                    double spread = Step(.34,1.056,age);
                    Arc(a+.1,.569,r+.132,y-.04,.012,Ink,knot*1.69,spread,.085,a);
                    Arc(a+.22,.41,r+.184,y+.121,.0055,Cyan,knot,spread,.031);
                    Arc(a-.28,.515,r*.59,y-.023,.012,Cyan,knot*1.34,spread);
                    double scale = .157*(1-.39*curl);
                    for (int j = 0; j < 3; j++)
                    {
                        double th = a+.252+.14*j;
                        Glyph((i+j+1)%8,P(th,r-.07,yy-.38),P(th+Pi/2,scale*(r-.07)/r,0),
                            new Point(0,scale,0),Mint,knot*1.21,Step(.21+.134*j,1.12,age),t < 4.4 ? .049 : .105+.10*fade);
                    }
                    for (int j = 0; j < 13; j++)
                    {
                        double u = Frac(Seq(i*20+j,2)+.62*t), aa = a+.136*Math.Sin(j*83)+.14*u;
                        Star(P(aa,r*(1+.035*Math.Cos(i+j)),yy+u*1.06-.47),.007,Cyan,power*Math.Sin(Pi*u)*1.8,.032*Seq(j+i,7));
                    }
                    for (int j = 0; j < 5; j++)
                        Flight(a+j*.057,r,yy+.31*Math.Sin(7.43*j),.38,5.863,.173,
                            (t-2.899-.062*i-j*.107)*1.673,j%2 == 1 ? Warm : Cyan,power*1.37,i+j);
                }
                double focus = Range(1.418,2.884,3.84,4.29,t);
                for (int k = 0; k < 7 && focus > 0; k++)
                {
                    double a = .69*t+Tau*k/7;
                    double sweep = Step(1.418+.098*k,2.56+.098*k,t);
                    if (sweep <= 0) continue;
                    int n = (int)Math.Ceiling(44*sweep);
                    for (int j = 0; j <= n; j++)
                    {
                        double u = j*sweep/n, sn = Math.Sin(Pi*u);
                        double h = y+.61*Math.Cos(5.1*u+.43)-.54*u;
                        double rr = r+.47*sn+.12*Math.Sin(Tau*u);
                        Point p = P(a+1.37*u,rr,h);
                        brush[j] = At(p,.031*sn*sn,focus*(.29+.46*sn));
                        hair[j] = At(p+new Point(0,.105*sn,0),.009*sn,focus*.74);
                    }
                    Ribbon(brush,n+1,Cyan);
                    Ribbon(hair,n+1,Mint);
                }
            }

            private void Spine()
            {
                double heat = Range(2.74,3.9,12.10,12.98,t);
                double front = SpineFront(t);
                // Two tapering brush tails pass behind the steel before settling on its edges.
                double ink = Range(2.61,3.28,4.07,4.84,t);
                if (ink > 0)
                {
                    double head = Step(2.61,4.47,t);
                    for (int d = -1; d <= 1; d += 2)
                    {
                        Mark tip = new Mark();
                        for (int i = 0; i <= 24; i++)
                        {
                            double u = i/24.0, v = head-.48*(1-u);
                            double r = .3+1.56*Sq(1-u), h = 6.56-2.17*v+.17*(1-u)*d;
                            Point p = P(d*1.13+8.9*(head-v)+.18*Math.Sin(6*v)+.65*(1-head),r,h);
                            Join(ref tip,p,.024*u*(1.4-u),Mint,ink*u*2.12,i == 0);
                        }
                        Spot(tip,9,10,Bright,ink*2.4);
                        Spot(tip,23,72,Cyan,ink*.84);
                    }
                }
                if (heat > 0)
                {
                    // The eight inscriptions remain between the raised ribs as the blade turns.
                    Point face = new Point(-right.Z,0,right.X);
                    for (int i = 0; i < 8; i++)
                    {
                        double h = 1.196+.713*i+.007*i*i;
                        double s = Step(front,front+.32,h);
                        if (s <= 0) continue;
                        Point position = new Point(0,h,0)+face*.14;
                        double ripple = .5+.5*Math.Cos(5.28*t+3.16*h);
                        Glyph(7-i,position,right*.227,new Point(0,.397,0),Honey,
                            heat*(.76+.75*ripple),s,pixels > 120 ? .018 : .047);
                    }
                    Point p = new Point(0,Math.Max(.01,front),0)+face*(.153*Clamp(front));
                    Glint(p,.323,Honey,heat*1.6);
                    Star(p,.694,Cyan,heat*.33*Step(4.7,4.12,t));
                    Star(p,.694,Ink,heat*.2*Step(4.12,4.7,t));
                }
                if (t > 4.2) BladeThunder(front);
            }

            // A discharge owns its path until it dies. Its two contacts slide down the lit blade.
            private void BladeThunder(double front)
            {
                double power = Range(4.2,5.31,14.7,15.55,t)*
                    (1.38+1.04*Math.Min(flash,1)-.71*Step(7.55,8.83,t)+.34*Step(10.54,11.9,t));
                if (power <= 0) return;
                Point face = new Point(-right.Z,0,right.X);
                double span = 7.23-Math.Max(.08,front);
                for (int j = 0; j < 7; j++)
                {
                    double clock = t*(1.74+.97*Random(811+j))+Random(91+j);
                    int seed = 313+j+11*(int)Math.Floor(clock);
                    double life = (Frac(clock)-.13*Seq(seed,0))/(.53+.34*Seq(seed,1));
                    double e = power*Range(0,.14,.42,1,life)*(.66+.64*Seq(seed,2));
                    if (e < .036) continue;
                    int side = j%2 == 0 ? 1 : -1;
                    double run = .36+.23*Seq(seed,3), travel = Step(0,.92,life);
                    double start = (1-run)*(.56*Seq(seed,4)+.44*travel);
                    double a = 7.23-span*start, b = a-span*run*(.13+.87*Step(0,.42,life));
                    Point root = right*(side*(.18+.14*Seq(seed,5)))+face*.14+new Point(0,a,0);
                    Point hit = right*(side*(.31-.11*travel)*Math.Min(1,b))+face*.13+new Point(0,b,0);
                    Lightning(root,hit,seed,e,.27+.24*Seq(seed,6),2,side);
                    Mark m = At(hit,0,0);
                    Spot(m,pixels*.073,pixels*.13,Warm,e);
                    Spot(m,pixels*.24,pixels*.53,Ink,.48*e);
                }
            }

            private static readonly double[] Corners = { .01,1.018,.001, .147,1.042,.011, .122,.9,.007,
                .254,.904,.006, .176,.764,.017, .316,.755,.003, .183,.679,.007, .226,.659,.01, .032,.293,.001 };
            private static readonly double[] Strikes = { 5.844,5.913,6.418,6.339,6.932,6.991 };

            private void Thunder()
            {
                double write = Step(3.96,5.6,t), recede = Step(7.12,8.33,t), end = Step(10.55,11.79,t);
                if (write <= 0 || end >= 1) return;
                double radius = (.27+3.71*Step(4.11,5.64,t))*(1-.49*recede)*(1-.97*end);
                double y = 4.01-2.74*end+.041*Math.Sin(t*3.26);
                double q = (1-.87*recede)*(1-end), summon = Range(5.32,5.94,6.87,7.75,t);
                double spin = -.7*(t-4.31-Math.Max(0,Math.Min(.74,t-10.04)))-.24-.4*Step(5.6,6.5,t)-.47*recede;
                Star(P(.088,.167,4.036),.74,Ink,.19*Range(4.24,5.17,6.84,7.64,t));
                for (int d = -1; d <= 1; d += 2)
                {
                    double hit = Step(4.12,d == 1 ? 4.94 : 5.26,t);
                    double head = spin+(d == 1 ? 0 : Pi)+.9;
                    if (t < 5.7)
                    {
                        double power = Range(4.035,4.26,5.05,5.72,t);
                        Point p = P(head-2.75,radius*.13,y);
                        for (int k = 1; k <= 6; k++)
                        {
                            double u = k*hit/6;
                            Point next = P(head+2.75*(u-1),radius*(.13+.87*u),y+.132*Math.Sin(u*8.12+t)*u+d*.16*u);
                            Lightning(p,next,96+(d+1)*8+k,1.65*power,.157*hit,0);
                            p = next;
                        }
                        Glint(p,.44,Warm,1.52*power);
                    }
                    for (int k = 0; k < 3; k++)
                    {
                        double e = q*hit*Step(4.1,5.5,t)*(k == 0 ? 1.76 : .68/(k*.43+1));
                        if (e < .018 || (k > 0 && e < .075 && recede > .6)) continue;
                        Mark prev = new Mark();
                        int n = (int)Math.Ceiling(hit*(k == 0 ? 48-15*recede : 31-11*recede));
                        for (int i = 0; i <= n; i++)
                        {
                            double u = hit*i/n;
                            Point p = P(head+u*2.47+.025*k,radius+(.39+.057*k)*Math.Sin(Pi*u*2.17+.13*k)
                                +.109*Math.Sin(u*17+k*.31),y+d*((.63+.068*k)*Math.Cos(Pi*u*2.27+k*.17)+.059*k));
                            Join(ref prev,p,.029/(1+k*.72)*Math.Pow(Math.Sin(Pi*u),.6),k == 0 ? Warm : Ink,e,i == 0);
                        }
                    }
                }
                for (int j = 0; j < 8; j++)
                {
                    double ready = Step(4.32+.113*j,5.19+.108*j,t);
                    if (ready <= 0) continue;
                    double a = spin+j*Pi/4, rad = radius*(1+.033*Math.Sin(3*a+t*4.13)), yy = y+.48*Math.Cos(2*(a-spin));
                    double power = q*ready*(.21+Clamp(.5+.5*Facing(P(a,1,0)))*.84)*(1+.24*flash);
                    double size = (j%2 == 1 ? .484 : .646)*(1-.34*recede)*(1-.6*end);
                    Point center = P(a,rad,yy), up = P(a,.11,size);
                    Glyph(j%2 == 1 ? 5-j%4 : 9,center,right*size,up,Honey,power*1.82,ready,
                        recede > .6 ? .042+.045*end : .011,.051/size,-t,5);
                    Glint(center-up*.853+right*(.051*Math.Sin(-.853*5-t)),.155,Ink,power);
                    Bloom(At(center-up*.77,0,0),At(center+up*.73,0,0),size*pixels*1.29,Ink,power*.29);
                    Star(center,.95,Ink,power*.19);
                    Bloom(At(P(a-.39,rad,yy),0,0),At(P(a+.39,rad,yy),0,0),size*pixels*1.75,Ink,power*.134);
                    double a2 = a+Pi/4;
                    Lightning(center-right*(.051*Math.Sin(t)),P(a2,radius,y+.48*Math.Cos(2*(a2-spin))),
                        61+j,power*(.91+.67*summon),.26+.086*Math.Sin(t*3.9+j),1);
                    for (int d = -1; d <= 1; d += 2)
                    {
                        Mark prev = new Mark();
                        for (int k = 0; k < Corners.Length; k += 3)
                        {
                            Point p = P(a+d*(.079+Corners[k]),Corners[k+1]*radius,
                                yy+.38*d*Math.Sin(k/3*.7)-.69*(1-Corners[k+1]));
                            Join(ref prev,p,Corners[k+2]*1.42,Honey,power*1.08,k == 0);
                        }
                    }
                    if (j%2 == 0 && t < 7.9)
                    {
                        double z = .61+flash*.59;
                        Lightning(center-up*.2+right*(.051*Math.Sin(-1-t)),P(a,.162,y+.72*Math.Sin(j+t*4.4)),
                            129+j,z*Range(4.421,5.12,7.13,7.92,t),.63,2);
                    }
                    for (int k = 0; k < 6; k++)
                        Flight(a,.97*rad,yy+.12*Math.Sin(k*4.3),-.55,3.847,.208,
                            (t-6.915-.069*j-.117*k)*1.8,Ink,power*1.48,k*.7);
                }
                for (int k = 0; k < 5; k++)
                    Arc(spin+Tau*k/5,1.28,radius*.542,y+.029,.011,Honey,q*write*1.21,1,.084,t*1.671);
                if (flash <= .015) return;
                for (int j = 0; j < Strikes.Length; j++)
                {
                    double born = Strikes[j], power = Pulse(born,.089,t)+.27*Pulse(born+.121,.086,t);
                    if (power < .012) continue;
                    int side = j%2 == 1 ? 1 : -1;
                    Point cloud = Cloud(side*(1.44+Random(j*3)*3.18),4.995+.657*Random(j+4));
                    Point target = P(side < 0 ? -1.61 : 1.53,radius*.984,y+.19);
                    Point knee = Cloud(side*(3.54+.86*Random(14+j)),2.015-1.06*Random(17+j));
                    Lightning(cloud,knee,204+j,power*4.53,.822,2);
                    Lightning(knee,target,213+j,power*4.44,.61,2);
                    Glint(target,.524,Ink,power*1.99);
                    Star(knee,1.56,Mist,power*.61);
                    Star(target,1.09,Ink,power*.31);
                }
            }

            private Point Cloud(double x, double y)
            {
                return new Point(0,aim,0)-eye*7+(right*x+vertical*y)*((1+7/dist)*1080/(pixels*11));
            }

            private readonly Point[] trunk = new Point[65], fork = new Point[17];
            private readonly double[] fraction = new double[65];

            private static Point Side(Point d)
            {
                double h = Math.Sqrt(d.X*d.X+d.Y*d.Y);
                return h > 1e-6 ? new Point(-d.Y/h,d.X/h,0) : new Point(1,0,0);
            }

            // Keep the original midpoint seeds at every detail level. Moving ends must not reroll the path.
            private void Branch(Point[] path, Point a, Point b, int n, int stride, double width,
                double id, double cycle, double change)
            {
                bool main = path == trunk;
                Point d = (b-a).Unit, x = Side(d), z = Cross(d,x);
                double decay = .59-.14*Clamp(2*width/(b-a).Length);
                path[0] = a;
                path[n] = b;
                for (int h = n/2; h >= stride; h /= 2, width *= decay)
                    for (int i = h; i < n; i += 2*h)
                    {
                        double k = id+i*13, f = .34+.32*Random(k);
                        Point left = path[i-h], v = path[i+h]-left;
                        double r = main ? k+cycle*997 : k;
                        double bend = 2*Random(r+1)-1, depth = 2*Random(r+2)-1;
                        if (main)
                        {
                            fraction[i] = Mix(fraction[i-h],fraction[i+h],f);
                            if (change > 0)
                            {
                                bend = Mix(bend,2*Random(r+998)-1,change);
                                depth = Mix(depth,2*Random(r+999)-1,change);
                            }
                            if (h == n/2) bend = (Random(k+3) < .5 ? -.55 : .55)+.36*bend;
                        }
                        double lean = (v.X*x.X+v.Y*x.Y)/Math.Max(1e-9,v.Length);
                        path[i] = left+v*f+x*(width*bend)+z*(width*.64*depth)-d*(.45*lean*width*bend);
                    }
            }

            private void Shoot(int n, int stride, double growth, double w, double energy)
            {
                double end = n*growth;
                Mark prev = At(fork[0],w,energy);
                for (int i = stride; i <= n && i-stride < end; i += stride)
                {
                    double q = Math.Max(0,1-i/end);
                    Point p = fork[i-stride]+(fork[i]-fork[i-stride])*Math.Min(1,(end-i+stride)/stride);
                    Join(ref prev,p,w*(.12+.88*Math.Sqrt(q)),Ink,energy*(.14+.86*q),false);
                }
            }

            private void Lightning(Point a, Point b, int seed, double strength, double spread, int branches, int edge = 0)
            {
                double length = (b-a).Length;
                if (length < 1e-6 || strength < .024) return;
                double key = seed*1237, clock = t*(1.85+Random(key)*1.05)+Random(key+1)
                    +.09*Math.Sin(4.3*t+Tau*Random(key+2));
                double cycle = Math.Floor(clock), age = clock-cycle;
                Point dir = (b-a).Unit, side = Side(dir), deep = Cross(dir,side);
                bool sky = seed >= 204 && seed <= 218;
                int stride = sky ? 1 : branches == 2 ? 2 : branches == 1 ? 4 : 8;
                if (!sky && edge == 0 && branches > 0)
                {
                    // Let the old path die before striking between the next two moving sigils.
                    strength *= Range(0,.09,.36+.29*Random(key+cycle),.97,age);
                    if (strength < .024) return;
                    key += 7919*cycle;
                }
                double scale = Math.Sqrt(strength);
                fraction[64] = 1;
                // Transient bolts change shape only at birth. Continuous cloud bolts blend between paths.
                bool blend = sky || branches == 0;
                Branch(trunk,a,b,64,stride,spread,key,blend ? cycle : 0,blend ? Step(.65,1,age) : 0);
                double drift = 1.6*t+7*Random(key+4);
                Mark prev = new Mark(), halo = new Mark(), start = new Mark();
                for (int i = 0; i <= 64; i += stride)
                {
                    double u = fraction[i], bow = spread*4*u*(1-u);
                    double sweep = Pulse(.5+.48*Math.Sin(drift),.26,u);
                    trunk[i] += side*(bow*(.36*sweep-.17+.56*edge))+deep*(bow*.21*Math.Cos(drift+2.4*u));
                    double phase = Frac(age-.24*u);
                    double hit = Step(0,.065,phase)*Step(.76,.18,phase)*
                        (.62+.72*Pulse(.095,.075,phase)+.39*Pulse(.36,.085,phase));
                    double pressure = .76+.27*Random(key+i*19+5)+.11*Math.Sin(19*u+drift);
                    double w = .009*scale*pressure*(.87+.25*hit);
                    double e = strength*((edge == 0 ? .51 : .89)+1.09*hit)*(.76+.28*pressure);
                    if (sky || strength > 1.05) Join(ref halo,trunk[i],w*(sky ? 4.4 : 3.6),Ink,e*.17,i == 0);
                    if (sky) w *= 1.26;
                    Join(ref prev,trunk[i],w,Warm,e,i == 0);
                    int span = sky ? 4 : 16;
                    if (i%span == 0)
                    {
                        if (i > 0) Bloom(start,prev,(sky ? 19 : 14)+8*scale,Ink,e*(sky ? .099 : .137));
                        start = prev;
                    }
                }
                int count = branches*3;
                for (int j = 0; j < count; j++)
                {
                    double k = key+4099+j*613;
                    double local = clock-.24*(j+.5)/count-.13*Random(k+1);
                    double birth = Math.Floor(local), life = local-birth, id = k+7919*birth;
                    int i = (int)(64*(.08+.76*(j+Random(id))/count))/stride*stride;
                    double grow = Step(0,.16+.17*Random(id+2),life);
                    double glow = Step(0,.08,life)*Step(.46+.43*Random(id+3),.22,life);
                    double power = strength*glow*(.52+.82*Random(id+7));
                    if (power < .04) continue;
                    double sign = edge != 0 && j%2 == 0 ? edge : Random(id+9) < .5 ? -1 : 1;
                    Point outward = side*sign+deep*(1.3*Random(id+4)-.65);
                    double reach = (.05*length+.79*spread)*(.48+.75*Random(id+5));
                    double run = Math.Min(.95,length*(.09+.22*Random(id+6)));
                    if (edge != 0) { reach *= 1.48; run *= 1.31; power *= 1.46; }
                    Point root = trunk[i], tip = root+dir*run+outward*reach;
                    double rough = .19*Math.Sqrt(run*run+reach*reach);
                    int skip = sky || edge != 0 ? 2 : 4;
                    Branch(fork,root,tip,16,skip,rough,id+17,0,0);
                    Shoot(16,skip,grow,.0078*scale,power);
                    if (grow > .5 && (branches == 2 || Random(id+8) < .48))
                    {
                        Point end = fork[8]+dir*(.45*run)-outward*(.29*reach);
                        Branch(fork,fork[8],end,8,skip,.41*rough,id+293,0,0);
                        Shoot(8,skip,2*grow-1,.0048*scale,.72*power);
                    }
                }
            }

            private static V SkyPoint(double u, double v)
            {
                double k = 1/(1-.152*v);
                return new V((u+.068*v)*k,3.24+(.62*v-.037*u*u-.052*u)*k);
            }

            private double Veil(V p)
            {
                double a = p.X-.19*(t-6.3);
                double h = p.Y+.14*Math.Sin(3*a+p.Y)+.055*Math.Sin(8*a-2*p.Y);
                double gap = Math.Sin(4.8*h+1.7*a)+.64*Math.Cos(7.1*h-2.6*a)+.32*Math.Sin(12*h+4*a);
                return skyLight*Step(.32,1.35,Math.Abs(p.X))*Step(1.54,2.2,h)
                    *(.07+.93*Step(-1.13,.38,gap+.48*skyFlash));
            }

            private void SkyGlyph(int id, double u, double v, double w, double h, int color, double power)
            {
                double e = Veil(SkyPoint(u,v))*power;
                if (e < .012) return;
                Glyph(id,new Point(u,v,0),new Point(w,0,0),new Point(0,h,0),color,e,
                    Step(5.67+.023*Math.Abs(u),6.02+.047*Math.Abs(u),t),w > 1 ? .006 : .023,0,0,4,true);
            }

            private Mark Dab(double u, double v, double pressure, double strength)
            {
                V p = SkyPoint(u,v);
                return new Mark(scene.Plane(p.X,p.Y),-7,.009*pixels*pressure/((1-.152*v)*(1+7/dist)),
                    Veil(p)*strength*(.72+.28*pressure));
            }

            private void Scroll(int side, double[] data)
            {
                double u = data[2], v = data[3], pressure = data[4];
                Mark prev = Dab(side*u,v,pressure,data[1]);
                for (int i = 5; i < data.Length; i += 5)
                {
                    double a = data[i], b = data[i+1], x = data[i+2], y = data[i+3], w = data[i+4];
                    int n = 3+(int)Math.Ceiling(5*Math.Sqrt(Sq(a-u)+Sq(b-v)+Sq(x-a)+Sq(y-b)));
                    for (int j = 1; j <= n; j++)
                    {
                        double f = (double)j/n, g = 1-f;
                        Mark m = Dab(side*(g*g*u+2*f*g*a+f*f*x),g*g*v+2*f*g*b+f*f*y,Mix(pressure,w,f),data[1]);
                        Stroke(prev,m,(int)data[0]);
                        prev = m;
                    }
                    u = x; v = y; pressure = w;
                }
            }

            private static readonly int[] SkyOrder = { 7,3,4,0,6,2,5,1, 2,6,1,5,3,7,0,4 };
            private static readonly double[] West = { -3.25,1.85,.038, -2.57,2.28,.025, -2.23,2.19,.042,
                -1.84,2.36,.024, -1.51,2.15,.019, -.9,2.35,.036 };
            private static readonly double[] East = { .54,2.12,.02, .98,2.36,.037, 1.49,2.17,.024,
                1.95,2.51,.032, 2.39,2.23,.022 };

            private void Sky()
            {
                skyFlash = Clamp(flash*.69);
                skyLight = skyFlash*(.93+.07*Math.Cos(8*(t-6.24)));
                SkyGlyph(9,-2.04,.26,1.46,1.38,Warm,.57);
                SkyGlyph(0,2.03,.32,1.47,1.91,SkyGold,.62);
                SkyGlyph(5,-4.51,.31,1.94,2.2,SkyGold,.32);
                SkyGlyph(8,4.47,.22,1.94,1.55,Warm,.35);
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int j = 0; j < SealScrolls.Length; j++) Scroll(side,SealScrolls[j]);
                    int start = side < 0 ? 0 : 8;
                    for (int i = 0; i < 8; i++)
                    {
                        double u = .86+.674*i;
                        SkyGlyph(SkyOrder[start+i],side*u,-2.47+.16*Math.Cos(u*1.38),.47,.57,Warm,.45+.29*Random(i+14*side+50));
                    }
                    SkyGlyph(SkyOrder[start+2],side*.69,1.84,.39,.49,Mist,.56);
                    SkyGlyph(SkyOrder[start+6],side*1.05,-.97,.37,.43,SkyGold,.6);
                    double[] nodes = side < 0 ? West : East;
                    Mark prev = new Mark();
                    for (int j = 0; j < nodes.Length; j += 3)
                    {
                        V p = SkyPoint(nodes[j],nodes[j+1]);
                        double e = Veil(p), scale = pixels/(1+7/dist), r = nodes[j+2]*scale*1.8;
                        Mark m = new Mark(scene.Plane(p.X,p.Y),-7,.0036*scale,.37*e);
                        if (j > 0) Stroke(prev,m,Mist);
                        Spot(m,r,r,Warm,e*1.7);
                        prev = m;
                    }
                }
            }

            private void Wheel()
            {
                if (t < 7.35) return;
                double close = Step(10.78,12.19,t);
                double hilt = 1.16;
                double spin = .277+.835*Math.Min(t-7.46,2.60)-.835/1.48*Sq(Math.Max(0,Math.Min(.74,t-9.32)))-1.085*close;
                double launch = Range(7.359,7.885,8.25,8.92,t);
                double radius = hilt*Step(7.54,8.632,t)*(1-close), y = 1.72*(1-close);
                double trace = Range(7.55,8.4,10.944,11.961,t), freeze = Pulse(10.676,.126,t);
                if (launch > 0)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        double g = Step(7.4+k*.177,8.97+k*.177,t);
                        Arc(.51+k,Tau-.06,5.96*g,.18+.023*k,.009,Ink,1.87*(1-g)*launch,1,.018);
                    }
                    Glint(new Point(0,.157,.031),.416,Warm,launch);
                }
                if (t < 12.19)
                {
                    double wave = Range(8.12,9.58,10.995,11.83,t);
                    for (int j = 0; j < 8; j++)
                    {
                        double a = spin*.52+j*Pi/4, f = Step(7.47+.049*j,8.384+.049*j,t);
                        double e = trace*(.9+.223*Math.Sin(t*6+j)), size = .154*(1-close);
                        Glyph(j,P(a,radius*.895,y+.04),P(a+Pi/2,size,0),P(a,-size,0),Warm,e*1.61,f,.048);
                        for (int d = -1; d <= 1 && e > .018; d += 2)
                        {
                            Mark inner = new Mark(), outer = new Mark();
                            for (int k = 0; k <= 6; k++)
                            {
                                double v = f*k/6, sn = Math.Sin(Pi*v);
                                Point p = P(a+d*.372*Math.Sin(Pi*v*.75),radius*(.23+.455*v),y+.14*Math.Sin(Pi*v*1.5));
                                Join(ref inner,p,.016*sn,Honey,e*1.16,k == 0);
                                p = P(a+d*(.086+.354*v),radius*.78*(1+.156*v),y+.029*Math.Cos(3*v));
                                Join(ref outer,p,.008*sn,Warm,e,k == 0);
                            }
                        }
                        Arc(a,Pi/4,radius*1.045,y,.011,Ink,e*1.47,f);
                        Arc(a-.515,.72,radius*.732,y,.008,Warm,e,f);
                    }
                    // Each of the eight sectors opens from a single blade to three, then five.
                    for (int tier = 0; tier < 3; tier++)
                    for (int group = 0; group < 8; group++)
                    for (int slot = -tier; slot <= tier; slot++)
                        BladeMark(tier,group,slot,spin,wave,freeze);
                    double q = Range(8.49,9.64,10.76,11.36,t);
                    for (int j = 0; j < 8 && q > 0; j++)
                    {
                        double a = spin+(j+.5)*Pi/4;
                        double r = 3.52*(1-close);
                        double e = q*(.83+.34*freeze);
                        Glyph(j,P(a,r*1.25,y+.77),P(a+Pi/2,.23,0),P(a,-.32,0),Warm,e,q,.035);
                        for (int d = -1; d <= 1; d += 2)
                        {
                            Mark prev = new Mark(), hook = new Mark();
                            for (int k = 0; k <= 16; k++)
                            {
                                double u = k/16.0, sn = Math.Sin(Pi*u);
                                Point p = P(a+d*(.067*sn+.386*u*u),r*(1.45-.48*u+.046*Math.Sin(7*u)),y+.79+.09*sn);
                                Join(ref prev,p,.016*sn,Cyan,e*.83,k == 0);
                                double b = 7.4*u, v = 1-.75*u;
                                Point bud = P(a+d*(.055-.054*v*Math.Cos(b)),r*(1.41-.24*u+.054*v*Math.Sin(b)),y+.78);
                                Join(ref hook,bud,.012*sn,Honey,e*.79,k == 0);
                            }
                        }
                    }
                }
                if (t < 10.62) return;
                Point tip = new Point(0,.022,.011);
                double blaze = Pulse(12.145,.094,t);
                double late = t+3.55;
                late -= .174*Step(18.51,18.837,late);
                double reson = Step(11.24,12.12,t)*(.916+.073*Math.Sin(8.6*t))*(1-.89*Step(18.36,18.88,late));
                Star(tip,1.094,Ink,.885*blaze);
                Star(tip,5.163,Ink,.962*blaze,.0047);
                Star(tip,.0075,Warm,3.8*blaze,1.487);
                Glint(tip,.33+.564*blaze,Warm,reson*3.06);
                Star(tip,.068+.111*blaze,Warm,reson*(11+9*Step(12,12.52,t)));
            }

            private static Point Grip(double a, double r, double reach, double y, double born, double k)
            {
                double turn = Step(0,.49,k), dive = Step(.29,1,k);
                double lift = .24*reach*Math.Sin(Pi*turn);
                return P(a-.73*dive,(r+reach*turn)*(.62+.38*born)*(1-dive),
                    (y+1.12*turn+.26*(1-born)-lift)*(1-dive));
            }

            // Open in three counter-rotating ranks. The eight outer points hold until the inside clears.
            private void BladeMark(int tier, int group, int slot, double spin, double wave, double freeze)
            {
                int band = Math.Abs(slot);
                bool lead = tier == 2 && slot == 0;
                double when = 7.78+.37*tier+.047*group+.114*band+(slot < 0 ? .066 : 0);
                int order = tier == 0 ? group : tier == 1 ? 8+8*(slot+1)+group :
                    lead ? 64+group : 32+16*(2-band)+2*group+(slot < 0 ? 1 : 0);
                double born = Step(when,when+.69,t);
                double ret = 10.76+.007*order+(lead ? .026*group : 0);
                double k = Clamp((t-ret)/(.54+.053*tier+(lead ? .075 : 0)));
                if (born <= 0 || k >= 1) return;
                double turn = Step(0,.49,k), dive = Step(.29,1,k);
                double a = group*Pi/4+spin+slot*(tier == 1 ? .211 : .134);
                if (tier == 1) a += .393+1.48*(2.139-spin);
                a -= .27*(1-born);
                double heading = a-.73*dive;
                double r = 1.16+1.19*tier+.045*band;
                double len = tier == 0 ? 1.05 : tier == 1 ? 1.22-.19*band : 1.71-.386*band;
                double y = 1.72+.41*tier+.062*Math.Sin(3*t+group*Pi/4+tier);
                double reach = len*born;
                // Turn through an upright pose before diving point first. Keep the hilt outside the tip.
                double lift = Math.Sin(Pi*turn)*reach*.67;
                double height = (y+.64*turn+.26*(1-born))*(1-dive);
                Point grip = Grip(a,r,reach,y,born,k);
                double enter = Step(.31,.89,k);
                Point tip = P(heading+.085*Math.Sin(Pi*turn),(r+reach*(1-turn))*(.62+.38*born)*(1-enter),
                    (height+lift+(.095+.18*(1-born))*reach*(1-turn))*(1-enter));
                Point delta = tip-grip;
                double size = (lead ? 1.29 : .87+.09*tier-.09*band)*born*(1-.74*dive);
                Point axis = P(heading+Pi/2,size,0);
                double chase = Sq(.5+.5*Math.Cos(6.1*(t-9.24)-group*Pi/2-.76*slot-1.2*tier));
                double power = born*(1+.36*freeze+.48*turn)*(1-.77*dive)*Step(1,.79,k)
                    * (lead ? 1.35 : .92-.105*band)*(1+wave*(.55*chase-.24));
                int edge = tier == 1 ? Mint : Honey;
                int glow = tier == 1 ? Cyan : Ink;
                Point guard = grip+delta*.218;
                Mark prev = At(grip,.015,power);
                Join(ref prev,guard,.019,Warm,power,false);
                Join(ref prev,grip+delta*.71,.012,edge,power*.82,false);
                Join(ref prev,tip,.002,edge,power*.53,false);
                for (int d = -1; d <= 1; d += 2)
                {
                    Point side = axis*d;
                    prev = At(guard+side*.036,.006,power);
                    Join(ref prev,grip+delta*.33+side*.074,.016,edge,power,false);
                    Join(ref prev,grip+delta*.74+side*.043,.009,edge,power*.82,false);
                    Join(ref prev,tip,.001,edge,power*.48,false);
                    prev = At(grip+delta*.24+side*.164,.003,power);
                    Join(ref prev,grip+delta*.18+side*.117,.012,Warm,power,false);
                    Join(ref prev,grip+delta*.228+side*.068,.018,Warm,power,false);
                    Join(ref prev,guard,.021,Warm,power,false);
                    if (slot == 0)
                    {
                        prev = At(grip+delta*.27,.011,power);
                        Join(ref prev,grip+delta*.36+side*.034,.012,Warm,power,false);
                        Join(ref prev,grip+delta*.49,.004,Warm,power,false);
                    }
                }
                Star(grip,.039,Warm,power);
                Bloom(At(guard,0,0),At(tip,0,0),size*pixels*.31+3,glow,power*.51);
                if (wave > .001 && k < .49)
                {
                    double u = Frac(1.17*t-.18*group-.064*slot-.25*tier);
                    Star(guard+(tip-guard)*u,.076,Bright,power*wave*chase*Math.Sin(Pi*u)*Step(.49,.11,k));
                }
                if (lead) Glint(tip,.139,Warm,power*.52);
                if (k <= .17) return;
                double rushing = Range(.17,.48,.76,1,k);
                Star(tip,.083,Warm,1.35*power*rushing);
                for (int i = 0; i <= 10; i++)
                {
                    double u = i*.1;
                    Point tail = Grip(a,r,reach,y,born,k-.34*u*turn);
                    Join(ref prev,tail,.024*(1-u),glow,power*rushing*(1-u),i == 0);
                }
            }
        }
    }
}
