using System;

namespace FlyingSwordTrail
{
    internal sealed partial class HeavenScene
    {
        private sealed class SealPainter
        {
            private const int Ink = 0xff9d38, Warm = 0xffde91, Cyan = 0x48ffdb, Mint = 0x92ffcc;
            private const int Honey = 0xffc559, Bright = 0xffefc6, Mist = 0x98d8ff;
            private const int Violet = 0x9eaaff;
            private static readonly int[] Currents = { Ice, Violet, 0xff5721 };
            private readonly HeavenScene scene;
            private double c, t, flash, pixels, dist, aim, skyFlash;
            private V center, across;
            private Colossus blade;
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

            // The original three rites share a clock. The outermost band stops with the point.
            private static readonly double[] Rites =
            {
                20.95, 0, 21.50, .94, 21.98, 1.74, 22.45, 2.92, 23.62, 3.76,
                24.35, 4.54, 24.92, 5.49, 25.24, 5.84, 26.2, 6.96, 27.45, 7.36,
                28.52, 8.55, 29.73, 9.61, 31, 10.65, 31.87, 11.49, 32.69, 12.19, 32.82, 12.4
            };

            public void Draw(double time, Colossus sword)
            {
                c = time;
                t = Along(Rites, 2, 1, c);
                blade = sword;
                flash = 1.1*Pulse(5.86,.076,t) + 1.61*Pulse(6.36,.081,t)
                    + 1.226*Pulse(6.96,.066,t) + .55*Range(5.64,6.07,6.89,7.411,t);
                skyFlash = Clamp(flash*.69);
                // Follow the blade through the descending ranks without foreshortening the outer text.
                double gate = Step(23.41,25.14,c), wheel = Step(27.31,29.58,c);
                double gather = Step(31,31.57,c);
                double az = -.28 + .52*Step(21,23.72,c) + .34*Step(24.25,26.44,c) - 1.08*Step(27.16,31.06,c);
                double el = -.54 + .077*gate -.091*Dip(c) -.288*wheel;
                double cloud = Skyward(c), shore = Earthward(c);
                az += .09*cloud - .04*shore;
                el += .049*cloud - .032*shore;
                right = P(az+Pi/2,1,0);
                eye = P(az,Math.Cos(el),Math.Sin(el));
                vertical = Cross(eye,right);
                dist = 23+5*gate+3*wheel;
                aim = 5.47-.04*gate-3.29*wheel;
                pixels = 139-31*gate-27*wheel+6*Step(29.54,31,c);
                pixels += 4*cloud - 2*shore;
                // The distant wheel follows the dolly with less parallax than the sword.
                if (c > 30.76)
                {
                    double retreat = Clamp(Math.Log(748 / (scene.Px(blade.Tip) * blade.W)) / Math.Log(748.0 / 65));
                    pixels *= 1 - .44 * retreat * Step(30.76, 30.94, c);
                }
                pixels *= 1-.16*Step(590,1300,scene._halfHeight);
                V tip = scene.At(sword.Tip), axis = scene.At(sword.At(1.45,0,0));
                double tilt = .047*Math.Sin(1.44*c)*(1-gate) - .018*wheel;
                across = D(tilt);
                double baseY = 511+49*gate-32*wheel;
                double follow = Math.Min(191,Math.Max(-176,tip.Y-795));
                center = new V(axis.X,baseY+.56*follow);
                center.Y -= 17*cloud + 12*shore;
                center = Mix(center,new V(960,541),gather);
                Wind();
                Scriptures();
                Thunder();
                Trinity();
            }

            public V Station(double side, double height)
            {
                return View(right*side+new Point(0,height,0));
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
                return new Mark(View(p), Facing(p), Scale(p)*w, power);
            }

            // Compare with the blade at the same height, even when looking down into the wheel.
            private void Stroke(Mark a, Mark b, int color)
            {
                double w = (a.Width+b.Width)*.5;
                double e = (a.Energy+b.Energy)*.5*Math.Min(1,w/.63);
                if (e < .026) return;
                scene.Line(a.Front+b.Front > .14 ? 42 : 26, a.Pos, b.Pos, Math.Max(1.02,w*1.22), color,
                    Math.Min(2.3,e*(.83+1.54/(1+3.5*e))));
            }

            private readonly Mark[] brush = new Mark[256];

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
                        scene.Quad(a.Front+b.Front > .14 ? 42 : 26,scene._art.Light,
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
                scene.Glow(p.Front > .07 ? 43 : 27, p.Pos, Math.Max(1.1,rx), color,
                    Math.Min(3,energy), Math.Max(1.1,ry));
            }

            // A shared, elongated halo preserves the nib and costs one quad for the whole stroke.
            private void Bloom(Mark a, Mark b, double radius, int color, double energy)
            {
                if (energy < .012) return;
                V d = b.Pos-a.Pos;
                scene.Glow(a.Front+b.Front > .14 ? 41 : 25,(a.Pos+b.Pos)*.5,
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

            private void Wind()
            {
                double inrush = Range(1,2.95,3.99,4.84,t), sparks = Range(4.5,5.89,7.64,8.59,t);
                double light = (.23+.79*Step(.63,2.5,t)+sparks)*Range(0,.31,11.71,12.37,t);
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

            private V View(Point p)
            {
                double u = p.X*right.X+p.Z*right.Z;
                double v = p.X*vertical.X+(p.Y-aim)*vertical.Y+p.Z*vertical.Z;
                return center+(across*u-across.Perp*v)*Scale(p);
            }

            // Lines in edict.png are unrolled bands. Each can move through the cloud independently.
            private void Inscription(int row, double y, double radius, double width, double angle,
                double alpha, double write = 1, bool above = false)
            {
                if (radius < .09 || width <= .01 || alpha < .015 || write < .002) return;
                double inner = radius - width*.5, outer = radius + width*.5;
                double v = row*160.0/2304, end = v+160.0/2304;
                int count = row == 3 ? 168 : row == 6 ? 180 : radius < 3 ? 96 : 144;
                double lead = Tau/count, step = above ? -lead : lead;
                Point ray = P(angle,1,0), origin = new Point(0,y,0);
                Point a = origin+ray*outer, b = origin+ray*inner;
                V va = View(a), vb = View(b);
                for (int i = 1; i <= count; i++)
                {
                    double theta = angle+step*i;
                    ray = P(theta,1,0);
                    Point c = origin+ray*outer, d = origin+ray*inner;
                    V vc = View(c), vd = View(d);
                    double u = (i-1)/(double)count;
                    double wet = write < 1 ? Step(Frac(u*4)*.69,Frac(u*4)*.69+.31,write) : 1;
                    if (row == 3 || row == 9 || row == 10)
                        wet = Step(0,.85,write) * (.76 + .24 * Math.Cos(u * Tau * 4 - 6 * write));
                    if (wet > .009)
                    {
                        int layer = Facing(a+c) > 0 ? 41 : 24;
                        scene.Quad(layer,scene._art.Edict,va,vc,vd,vb,alpha*wet,1,
                            (8+4080*u)/4096,v,(8+4080.0*i/count)/4096,end);
                    }
                    va = vc; vb = vd; a = c;
                }
                if (write < 1)
                    for (int i = 0; i < 4; i++)
                    {
                        double theta = angle+(above ? -1 : 1)*(i+write)*Pi*.5;
                        Glint(P(theta,radius,y),.17,row < 3 || row == 8 ? Cyan : row >= 4 && row <= 7 ? Violet : Honey,
                            alpha*Math.Sin(Pi*write)*1.56);
                    }
            }

            // The ink of the central seal transfers onto the blade. Outer gates pass around it.
            private void SealEye(int gate, Point center, Point x, Point z, double alpha)
            {
                if (alpha < .015) return;
                double ox = gate < 0 ? 272 : 768+440*gate;
                double size = gate < 0 ? 260 : 217;
                int n = gate < 0 ? 10 : 4;
                for (int j = 0; j < n; j++)
                {
                    double h = 1-2.0*j/n, h1 = 1-2.0*(j+1)/n;
                    Point first = center+z*h, last = center+z*h1;
                    for (int i = 0; i < n; i++)
                    {
                        double a = 2.0*i/n-1, b = 2.0*(i+1)/n-1;
                        Point left = x*a, rightEdge = x*b;
                        int layer = gate < 0 || Facing(center) > 0 ? 43 : 25;
                        scene.Quad(layer,scene._art.Edict,
                            View(first+left),View(first+rightEdge),View(last+rightEdge),View(last+left),
                            alpha,1,(ox+a*size)/4096,(2032-h*size)/2304,(ox+b*size)/4096,(2032-h1*size)/2304);
                    }
                }
            }

            // Thin shafts describe the volume between registers, including when the plane is edge-on.
            private void Shafts(double radius, double height, double reach, double spin, double light, int color)
            {
                if (light < .01 || radius < .12) return;
                for (int i = 0; i < 64; i++)
                {
                    double k = Seq(i,2), width = i%8 == 0 ? .38 : .08+.18*Seq(i,9);
                    double a = spin+Tau*(i+.37*Seq(i,5))/64;
                    double h = reach*(.21+.69*k+.10*Math.Sin(t*5+13*i));
                    Point p = P(a,radius,height), q = p+new Point(0,h,0);
                    double e = light*(i%8 == 0 ? 1 : .29+.35*k);
                    Mark foot = At(p,0,0), crown = At(q,0,0);
                    Bloom(foot,crown,width*pixels,color,e*.27);
                    if (i%4 != 0) continue;
                    Star(p,.19,color,e,.09);
                    Star(p,.014,Mist,.76*e,.44);
                    Bloom(foot,crown,.031*pixels,color,e*.25);
                }
            }


            private void Scriptures()
            {
                if (t <= .055 || c >= 31.64) return;
                double bloom = Step(.055,1.05,t), open = Step(.24,1.83,t);
                double split = Step(1.81,3.16,t), close = Step(31,31.64,c);
                double gate = Step(23.41,24.78,c), wheel = Step(27.26,28.97,c);
                double ink = bloom*(1-close)*(1-.78*Step(22.51,23.47,c))*(1-.77*gate);
                double h = 6.91-2.29*split-.09*close+1.49*gate-1.17*wheel;
                double size = (.28+1.15*bloom)*(1-.77*close);
                double angle = .07+.96*t+1.74*close;
                double breath = Range(.055,.37,.44,1.54,t)+Pulse(3.64,.22,t);
                Glint(new Point(0,h,.12),.47,Cyan,breath);
                SealEye(-1,new Point(0,h,0),P(angle+Pi/2,size,0),P(angle,size,0),ink*.92*Step(23.53,22.4,c));

                double radius = (.34+.66*open)*(1-.81*close)*(1-.27*gate);
                double a = .21+.39*t+.51*open+1.73*close;
                double b = -.07-.27*t+.98*close;
                double upper = 6.91+1.21*split-.08*gate+1.04*wheel;
                Inscription(0,h+.32*split,radius*1.87,radius*.94,a,ink,Step(.28,1.34,t));
                Inscription(1,7.17-.47*split-1.46*close,radius*2.98,radius*1.05,b,ink,Step(.48,1.68,t));
                Inscription(2,upper,4.05*radius,.99*radius,a-.36,.91*ink,Step(.63,1.93,t));
                Inscription(8,upper+.14*split,4.78*radius,.51*radius,b,.94*ink,Step(.75,2.09,t));
                double linger = Range(1.76,2.88,3.63,4.29,t);
                Shafts(4.69*radius,upper,-2.53-.98*split,b,ink*open*.91,0x409ab7);
                Shafts(1.9*radius,h,2.87*split,-a,ink*split*.44,Cyan);
                Inscription(8,h+.12,4.66*(1-.89*close),.33*(1-.8*close),-a,.67*linger,Step(1.44,2.47,t));
                for (int i = 0; i < 8; i++)
                {
                    double s = b+Tau*(i+.5)/8;
                    double note = Pulse(1.53+.18*i,.16,t);
                    double hit = Step(1.04+.13*i,1.66+.13*i,t)*ink;
                    Point top = P(s,4.78*radius,upper);
                    Point foot = P(s,4.78*radius,h+.12);
                    Bloom(At(top,0,0),At(foot,0,0),pixels*.38,Cyan,hit*split*(.12+.48*note));
                    Star(top,.094,Mist,hit*(.79+2.07*note),.35);
                    Glint(foot,.157,Mint,hit*(.62+note));
                    for (int q = 0; q < 3; q++)
                    {
                        double u = (t-2.57-.117*i-.091*q)*1.23;
                        Flight(s,4.76*radius,upper-.46*q,1.37,5.32,.17,u,q == 0 ? Gold : Cyan,1.53,i);
                    }
                    Glint(P(s,.22,h),.31,Cyan,Pulse(3.62+i*.084,.079,t)*1.63);
                }
                for (int j = 0; j < 2; j++)
                {
                    double a0 = angle+Pi*j;
                    Point eyelet = P(a0,size*.392,h);
                    double flow = ink*Step(.26,.95,t)*(.27+.73*Pulse(2.84+.25*j,.23,t));
                    // Each eye carries one current down. They cross at different depths.
                    double dive = (t-1.51-.23*j)/2.08;
                    if (dive > 0 && dive < 1.21)
                    {
                        double k = Range(0,.23,.81,1.21,dive);
                        int tint = j == 0 ? Warm : Cyan;
                        for (int l = 0; l < 37; l++)
                        {
                            double f = l/36.0, u = dive-.37*(1-f);
                            double wave = Step(0,1,u);
                            double turn = a0+6.78*wave;
                            double r = Mix(4.07,.53,wave);
                            Point q = P(turn,r,upper+(h-upper)*wave);
                            brush[l] = At(q,.042*f,k*f*1.55);
                            if (l == 36) Glint(q,.23,tint,k*1.48);
                            if (l % 4 == 0) Star(q,.28,tint,f*k*.23);
                        }
                        Ribbon(brush,37,tint);
                    }
                    Star(eyelet,.109,j == 0 ? Cyan : Warm,flow*1.14);
                    Arc(a0-.85,1.76,radius*2.43,h+.41,.013,j == 0 ? Mint : Mist,flow*1.8,1,.078,angle);
                }
                Star(new Point(0,h,0),2.01,Cyan,.21*ink+.47*breath,.33);
            }


            private static readonly double[] Strikes = { 5.844,5.913,6.418,6.339,6.932,6.991 };

            // The sky and the lower register turn independently until their eight stations line up.
            private void Thunder()
            {
                if (t <= 3.74 || c >= 32.25) return;
                double open = Step(3.76,5.18,t);
                double lockIn = Step(5.47,5.84,t);
                double retreat = Step(26.86,28.79,c), down = Step(31.12,32.12,c);
                double wheel = Step(27.42,29.45,c);
                double align = .54+Pi/8+.47*Step(6.97,8.16,t)+.55*wheel;
                double angle = align-.89*(1-Step(3.76,4.79,t))+.39*retreat;
                double high = align+1.52*(1-Step(4.07,5.46,t))-.59*retreat;
                double y = 4.26-.66*down+3.51*wheel;
                double height = 10.66-.84*lockIn-4.6*down-1.1*wheel;
                double wet = open*(1-retreat)*(1-.57*wheel);
                double r = (1.07+4.46*open)*(1-.81*retreat)*(1-.25*wheel);
                double expand = Step(4.23,5.62,t);
                double vault = (2+8.18*expand)*(1-.8*down);
                double ceiling = expand*(1-down)*(1-.74*wheel);
                Inscription(4,height,.67*vault,.162*vault,high-Pi/8,ceiling*(.76-.164*skyFlash),expand);
                Inscription(6,height+.51,vault*.903,.153*vault,high*1.71,ceiling*.59,expand);
                Inscription(7,height+.65,vault,.062*vault,high*1.42,ceiling*.82,expand);
                Shafts(.74*vault,height,-5.24,high,ceiling*(.74+.19*flash),Violet);
                Inscription(5,y,.58*r,.21*r,angle-Pi/8,wet*.89,Step(4.18,5.38,t));
                Inscription(7,y,.741*r,.077*r,-1.3*angle,wet*.86,Step(4.19,5.51,t));
                for (int j = 0; j < 8; j++)
                {
                    double delay = 3.89+.053*j;
                    double arrive = Step(delay,delay+.63,t);
                    if (arrive <= 0) continue;
                    // The two paths cross at different altitudes, then settle onto the eight fixed trigrams.
                    double phase = Step(4.54+.025*(j/2),5.49+.025*(j/2),t);
                    double sideStep = j%2 == 0 ? 1 : -1;
                    double orbit = angle+(j+sideStep*(1-phase))*Pi/4;
                    double cross = sideStep*Math.Sin(Pi*phase);
                    double power = arrive*(1-retreat)*(1-.52*wheel);
                    double beat = Pulse(5.83+.55*(j%3),.153,t);
                    double offset = .87*Range(6.84+.06*(j%3),7.50+.08*(j%3),7.72,8.32,t);
                    Point foot = P(orbit,r*(1+.133*cross-.22*offset),y+.26*(1-phase)+.79*cross-offset);
                    Point top = P(high+j*Pi/4,.71*vault,height);
                    double size = r*(.19+.019*beat)*arrive*(1-.11*wheel);
                    double side = Math.Abs(foot.X*right.X+foot.Z*right.Z);
                    double show = .36+.64*Step(.21,1.63,side);
                    Point x = P(orbit+Pi/2,size,0), z = P(orbit,size,.21*size);
                    double tilt = Step(4.54,5.41,t)*Step(9.2,7.36,t);
                    z.Y += .33*size*tilt*Math.Cos(orbit-.56);
                    Relief(Facing(foot)>0 ? 42 : 25,5,foot,x*1.34,z*1.48,.69*power*show);
                    SealEye(j,foot,x*.90,z*.90,show*power);
                    double light = power*lockIn*(.42+.77*beat)*(1-.86*wheel);
                    Bloom(At(top,0,0),At(foot,0,0),pixels*.69,Violet,.64*light);
                    double release = (t-5.48-.55*(j%3))/.66;
                    if (release > 0 && release < 1.19)
                    {
                        double rush = Step(.02,.88,release);
                        double heat = Range(0,.35,.59,1.19,release)*power;
                        Point lead = top+(foot-top)*rush;
                        Bloom(At(lead,0,0),At(lead+(top-foot)*.18,0,0),.13*pixels,White,heat*.94);
                        Glint(lead,.28,White,1.34*heat);
                        Arc(orbit-.95,.95,r*(.75+.25*rush),y,.042,White,1.21*heat,rush);
                    }
                    Star(top,.27,White,light*1.27);
                    Lightning(top,foot,19+j,light*(.88+1.71*beat),.61,2, tint: Violet);
                    if (beat > .04 || (j%3 == 0 && t < 7.62))
                        Lightning(foot,P(orbit,.16,y+.49*Math.Sin(j+t)),152+j,
                            light*(.76+1.94*beat),.71,2, tint: Violet);
                    Glint(foot,.16+.29*beat,Violet,light*(1+beat));
                    for (int i = 0; i < 4; i++)
                        Flight(orbit,r*.84,foot.Y-.13*i,-.41,3.78,.19,(t-6.72-.093*j-.16*i)*1.88,Violet,power*1.74,i*.7);
                }
                double thread = Range(7.08,7.62,7.87,8.49,t);
                Star(new Point(0,y,0),3.24,Violet,thread*.58,.031);
                Star(new Point(0,y,0),.24,White,thread*.72,1.34);
                double run = Range(5.4,5.79,6.97,7.63,t);
                for (int j = 0; j < 2; j++)
                {
                    double arc = angle+Pi*j+Tau*Step(5.31,7.39,t);
                    Arc(arc-.76,.72,.747*r,y,.025,White,1.84*run);
                    Glint(P(arc,.747*r,y),.18,White,run*.87);
                }
                if (flash <= .015) return;
                for (int j = 0; j < Strikes.Length; j++)
                {
                    double born = Strikes[j], power = Pulse(born,.089,t)+.27*Pulse(born+.121,.086,t);
                    if (power < .012) continue;
                    int side = j%2 == 1 ? 1 : -1;
                    double theta = angle+side*Pi/2;
                    Point cloud = Cloud(side*(1.44+Random(j*3)*3.18),4.995+.657*Random(j+4));
                    Point target = P(theta,r,y);
                    Point root = right*(side*.16)+new Point(0,y+.29-.46*side,0);
                    Point knee = Cloud(side*(3.54+.86*Random(14+j)),2.015-1.06*Random(17+j));
                    Lightning(cloud,knee,204+j,power*4.53,.822,2, tint: Violet);
                    Lightning(knee,target,213+j,power*4.44,.61,2, tint: Violet);
                    Lightning(target,root,264+j,power*2.52,.49,2, tint: Violet);
                    Glint(target,.524,Violet,power*1.99);
                    Glint(root,.33,Violet,power*1.55);
                    Star(knee,1.56,Mist,power*.48);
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

            private void Shoot(int n, int stride, double growth, double w, double energy, int tint)
            {
                double end = n*growth;
                Mark prev = At(fork[0],w,energy);
                for (int i = stride; i <= n && i-stride < end; i += stride)
                {
                    double q = Math.Max(0,1-i/end);
                    Point p = fork[i-stride]+(fork[i]-fork[i-stride])*Math.Min(1,(end-i+stride)/stride);
                    Join(ref prev,p,w*(.12+.88*Math.Sqrt(q)),tint,energy*(.14+.86*q),false);
                }
            }

            private void Lightning(Point a, Point b, int seed, double strength, double spread, int branches, int edge = 0, int tint = Ink)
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
                    if (sky || strength > 1.05) Join(ref halo,trunk[i],w*(sky ? 4.4 : 3.6),tint,e*.17,i == 0);
                    if (sky) w *= 1.26;
                    Join(ref prev,trunk[i],w,tint == Ink ? Warm : White,e,i == 0);
                    int span = sky ? 4 : 16;
                    if (i%span == 0)
                    {
                        if (i > 0) Bloom(start,prev,(sky ? 19 : 14)+8*scale,tint,e*(sky ? .099 : .137));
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
                    Shoot(16,skip,grow,.0078*scale,power,tint);
                    if (grow > .5 && (branches == 2 || Random(id+8) < .48))
                    {
                        Point end = fork[8]+dir*(.45*run)-outward*(.29*reach);
                        Branch(fork,fork[8],end,8,skip,.41*rough,id+293,0,0);
                        Shoot(8,skip,2*grow-1,.0048*scale,.72*power,tint);
                    }
                }
            }

            // Atlas origins in 512 px cells. The last two tiles share the human rim's shape.
            private static readonly int[] SealX = { 0, 4, 4, 5, 4, 5, 6, 6 };
            private static readonly int[] SealY = { 0, 0, 2, 2, 3, 3, 0, 2 };

            // A flat mark on a plane in the array. The dragons and the gate tablets turn independently of their lettering.
            private void Relief(int layer, int tile, Point origin, Point x, Point z, double energy)
            {
                if (energy < .012) return;
                bool rim = tile == 1 || tile >= 6;
                int size = tile == 0 ? 2048 : rim ? 1024 : 512;
                int u = SealX[tile]*512, v = SealY[tile]*512;
                int n = tile == 0 ? 18 : rim ? 8 : 4;
                int g = scene.Grid(layer,scene._art.Sancai,n+1,n+1,energy);
                for (int j = 0; j <= n; j++)
                for (int i = 0; i <= n; i++)
                {
                    double a = i/(double)n, b = j/(double)n;
                    Point p = origin + x*(2*a-1) + z*(1-2*b);
                    scene.Node(g++,View(p),(u+size*a)/4096,(v+size*b)/2048,1);
                }
            }

            // A mantle of moving fire on the outside of the register, lit by three converging waves.
            private void Fire(double altitude, double radius, double breadth, double spin, double power)
            {
                if (radius <= .1 || power < .01) return;
                const int count = 108, rows = 6;
                int g = scene.Grid(23,scene._art.Rift,count+1,rows+1,power);
                for (int j = 0; j <= rows; j++)
                for (int i = 0; i <= count; i++)
                {
                    double q = j/(double)rows, a = Tau*i/count;
                    double curl = .044*Math.Cos(6*a-5*t)+.029*Math.Sin(12*a+7*t);
                    double light = Math.Sin(q*Pi)*(.39+.27*Math.Sin(3*a+spin));
                    double h = altitude + .39*Math.Sin(a*3-2*t)*q;
                    Point p = P(a+spin+curl*q,radius+breadth*(q-.5+curl),h);
                    scene.Node(g++,View(p),i/(double)count,q,light);
                }
            }

            // A wake runs between the two rows of guards. The tips remain outside the fire.
            private void Wake(V origin, double axis, double size, double depth, double power, double seed, bool crimson)
            {
                if (power < .02) return;
                V x = D(axis)*size, y = x.Perp*depth;
                const int cols = 39, rows = 6;
                int g = scene.Grid(43,crimson ? scene._art.CrimsonWake : scene._art.Rift,cols,rows,power);
                for (int j = 0; j < rows; j++)
                for (int k = 0; k < cols; k++)
                {
                    double u = k/(cols-1.0), v = j/(rows-1.0);
                    double a = (u-.5)*3.89 + .11*Math.Cos(4*u+c*3+seed);
                    double r = 1 + (v-.5)*(.94-.41*u) + .12*Math.Sin(a*4-c*6+seed);
                    V p = origin + (x*Math.Cos(a) + y*Math.Sin(a))*r;
                    scene.Node(g++,p,u,v,Math.Sin(Pi*u)*Math.Sin(Pi*v));
                }
            }

            // Swords around the three seals describe a vault, a ridge and twin spirals.
            private void Escort(int kind, V knot, double radius, double age, double fly, double power, double charge)
            {
                int tint = Currents[kind];
                double beat = c-29.31-.61*kind;
                double peak = Pulse(.01,.17,beat);
                double tilt = kind == 0 ? -.16 : kind == 1 ? -.35 : .33;
                double phase = age*1.52+kind*2.11;
                tilt += .17*Math.Sin(phase)+.53*(1-Step(.23,1.31,age));
                double reach = radius*(1+.12*peak+.085*Math.Cos(phase));
                double turn = tilt+(kind == 0 ? -Pi/2 : kind == 1 ? Pi/2 : .03);
                Wake(knot,turn,reach*1.49,1.26,power*(.90+.27*peak),kind,kind == 2);
                Wake(knot,turn+Pi,reach*1.29,1.49,power*.61,kind+3,kind == 2);
                V target = scene.At(blade.At(.68+.24*kind,0,.061));
                target.Y = Math.Min(875,Math.Max(192,target.Y));
                int n = kind == 2 ? 10 : 9;
                for (int j = 0; j < n; j++)
                {
                    double f = (j+.5)/n;
                    double born = Step(.04+.29*f,.68+.44*f,age);
                    if (born <= 0) continue;
                    double x = 2*f-1, w = Math.Abs(x);
                    double z = Math.Cos(x*5+phase*1.42);
                    V axis = D(tilt);
                    double len = 1.92-.81*w+.18*z;
                    V dir = (axis.Perp*(-.88)+axis*x*.91).Unit;
                    V spot = axis*x*1.72 + axis.Perp*(.24*z+.77*w*w-.64);
                    if (kind == 1)
                    {
                        dir = (axis.Perp*.98+axis*x*.14).Unit;
                        len *= .91;
                        spot = axis*x*1.72 + axis.Perp*(.37*z+.32-.46*w*w);
                    }
                    if (kind == 2)
                    {
                        double side = j%2 == 0 ? 1 : -1;
                        double row = (j/2)/4.0;
                        axis = D(.31*Math.Sin(phase));
                        spot = axis*(.25-1.31*row)+axis.Perp*(side*(2.47-1.76*row+.036*z));
                        dir = (axis.Perp*(-side*(.38-.34*row+.026*z))-axis).Unit;
                        len = 1.22+.64*row+.09*z;
                    }
                    double size = len*reach*(.73+.31*born);
                    // The ranks rise in a wave. The discharge travels from the outermost tips.
                    double lift = charge < -.4 || charge > .65 ? 0 :
                        Pulse(.1-.16*w,.21,charge)*Range(-.4,-.12,.34,.65,charge);
                    double leap = Pulse(.071-.14*w,.13,beat)+.57*lift;
                    V tip = knot+spot*reach+dir*(size*(1.07-1.12*(1-born)+.41*leap));
                    V tail = tip-dir*size;
                    double snap = Step(.17*f,.72+.25*f,fly);
                    V aim = (target-knot).Unit;
                    V arc = aim.Perp*(x*radius*2.5*Math.Sin(snap*Pi));
                    tip = Mix(tip,target,snap)+arc;
                    tail = Mix(tail,target-aim*size*.71,snap*snap)+arc*.92;
                    double energy = power*born*(1-Step(.65,1,snap))*(.85+.15*z);
                    if (energy < .015) continue;
                    V delta = tip-tail;
                    V edge = delta.Perp*.032;
                    double hot = Pulse(.11+.15*z,.191,beat)+1-born+snap+.78*lift;
                    double angle = Math.Atan2(delta.Y,delta.X);
                    int layer = 44;
                    scene.Glow(layer,(tip+tail)*.5,size,tint,energy*(.86+.61*hot),size*.19,angle);
                    scene.Sword(layer,tip,delta,delta.Length,.17,energy);
                    scene.Line(layer,tip,tail+delta*.72+edge,1.32,tint,energy*(1.18+hot));
                    scene.Line(layer,tail+delta*.72+edge,tail+delta*.30+edge,1.19,Warm,energy*(.91+.81*hot));
                    scene.Glow(layer,tip,20+21*hot,tint,energy*(.96+hot));
                    scene.Glow(layer,tail+delta*.55,size*.78,tint,energy*(.43+.75*hot),size*.107,angle);
                    scene.Glow(layer,tip,size*.33,Bright,energy*hot,3.4);
                    double fire = Range(-.12,.082,.27,.49,beat+.13*w)*energy;
                    if (fire > .012)
                    {
                        V root = Mix(tip,knot,Step(-.11,.16,beat+.13*w));
                        V end = Mix(root,target,Step(.08,.37,beat+.13*w));
                        V elbow = (root+end)*.5+aim.Perp*(x*radius*.91);
                        scene.Line(45,root,elbow,1.75,tint,fire*1.49);
                        scene.Line(45,elbow,end,1.4,Warm,fire*1.57);
                        scene.Glow(45,end,46,tint,fire*1.16);
                    }
                }
            }


            // Send the last three strokes to progressively lower points on the bevel.
            private void Relay(int i, V knot, double u)
            {
                if (u <= 0 || u >= 1) return;
                int tint = Currents[i];
                double heat = Range(0,.19,.66,1,u);
                double h = (1.20-.42*i)*(1-Step(.55,1.09,u));
                V edge = scene.At(blade.At(h,scene.Outline(h,i == 2),0));
                double lead = Step(0,.65,u);
                V head = Mix(knot,edge,lead);
                V bow = (edge-knot).Perp.Unit * ((i == 0 ? -1 : 1)*112*Math.Sin(Pi*lead));
                head += bow;
                V tail = Mix(knot,edge,Step(.47,1,u));
                scene.Bolt(45,tail,head,106,5.2,838+i,c*2.56,1.88*heat,tint);
                scene.Line(45,tail,head,31,tint,.27*heat);
                scene.Glow(45,knot,233,tint,.67*heat);
                scene.Glow(45,head,140,tint,heat);
                scene.Glow(45,head,43,Pale,1.6*heat);
                scene.Glow(45,head,241,tint,.61*heat,29,Math.Atan2(head.Y-tail.Y,head.X-tail.X));
            }

            private void Trinity()
            {
                if (c < 27.26 || c > 32.74) return;
                double rise = Step(27.76,28.59,c), open = Step(28.19,29.26,c);
                double pressure = Step(29.53,31,c);
                double pulse = Pulse(28.60,.148,c);
                // The dragon sinks into shadow during the relay. All three ranks return for the final charge.
                double relay = Range(27.82,28.55,30.68,30.97,c);
                double take = Step(31.33,32.74,c), turn = Step(31.05,32.39,c);
                double bearing = .32+1.07*Step(27.17,28.63,c)+1.41*Step(28.01,31.22,c)+.79*turn;
                double spin = bearing-.70+1.02*open+.47*pressure;
                // Carry the dragon and its inner rings through the three staggered discharges.
                spin += .174*Range(30.81,31.12,31.12,31.59,c);
                double y = 2.31+2.7*(1-rise)-.44*pulse-.52*pressure;
                double size = (.28+.48*rise+.24*open)*(1-.38*take);
                double r = (5.92+.57*pressure+.29*pulse)*size;

                // The outer seals summon the three currents before the dragon is visible.
                for (int i = 0; i < 3; i++)
                {
                    double age = c-27.26-.31*i, born = Step(0,.59,age);
                    double fly = Step(31.01+.26*i,31.71+.32*i,c);
                    if (born <= 0 || fly >= 1) continue;
                    double flashAt = 29.31+.61*i;
                    double strike = Pulse(flashAt,.19,c);
                    double advance = Range(-.34,-.10,.13,.46,c-flashAt);
                    double lit = Math.Max(advance,Range(.0,.29,.54,.86,age));
                    double wait = 1-lit;
                    double settle = Step(.11,1.47,age);
                    double lift = (i == 0 ? 1 : i == 1 ? -1 : 0);
                    double hand = i == 2 ? 1 : -1;
                    double lateral = hand*((i == 0 ? 7.01 : i == 1 ? 6.21 : 7.24) + 3.3*(1-born) - .39*pressure);
                    double v = lift*(1.63+1.04*settle+.09*strike) + .33*Math.Sin(age*2.2+i);
                    if (i == 1) v += .98*pressure;
                    double a = Math.Atan2(v/.55,lateral);
                    double orbit = Math.Sqrt(lateral*lateral+v*v);
                    double ground = aim;
                    Point p = new Point(0,ground,0) + right*lateral + vertical*v + eye*(.59+1.4*Math.Cos(1.93*age)-1.06*pressure);
                    double extent = (1.16+.11*pressure+.24*Pulse(.53,.16,age))*born*(1-.55*fly);
                    extent *= 1-.13*wait+.091*advance;
                    double roll = (.50*c+1.76*born+.68*i+1.2*fly)*(i == 1 ? -1 : 1);
                    Point h = (right+eye*(hand*(.25+.14*Math.Sin(age*2))))*extent;
                    Point normal = (vertical+eye*(.25*lift))*extent;
                    Point side = h*Math.Cos(roll)-normal*Math.Sin(roll);
                    Point up = h*Math.Sin(roll)+normal*Math.Cos(roll);
                    int layer = 46;
                    double e = born*Step(1,.60,fly)*(1-.72*wait);
                    double spark = Pulse(.43,.092,age)+Pulse(28.51,.15,c)+Pulse(29.31+.61*i,.21,c);
                    double flow = e*(.66+.41*pressure+spark);
                    V knot = View(p);
                    int tint = Currents[i];
                    scene.Glow(29,knot,extent*pixels*2.17,tint,flow*.42);
                    if (e > .01)
                    {
                        Mark prev = new Mark();
                        for (int l = 0; l < 3; l++)
                        {
                            double angle = roll+l*Tau/3;
                            for (int j = 0; j <= 17; j++)
                            {
                                double f = j/17.0;
                                double r0 = 1.22-.23*f+.063*Math.Sin(c*5+l+f*7);
                                double az = angle+1.98*f;
                                Point q = p+(h*Math.Cos(az)+normal*Math.Sin(az))*r0;
                                Join(ref prev,q,.023*f,tint,flow*f,j == 0);
                                if (j == 17) Star(q,.11,Warm,flow);
                            }
                        }
                    }
                    // The three smaller seals discharge in succession. The last strokes outrun their sources.
                    if (fly > 0)
                    {
                        V home = scene.BrandPoint(blade,3*i+2);
                        home.Y = Math.Min(876, Math.Max(202,home.Y));
                        V ray = Mix(knot,home,Step(.025,.771,fly));
                        double flame = Range(0,.23,.64,1,fly);
                        V d = ray-knot;
                        double reach = Math.Max(80,d.Length);
                        scene.Glow(39,ray,272,Warm,flame*.53);
                        scene.Glow(39,(knot+ray)*.5,reach*.88,tint,flame*.84,78,Math.Atan2(d.Y,d.X));
                        scene.Bolt(45,knot,ray,reach*.25,6.8,620+i,c,flame*2.04,tint);
                        for (int j = 0; j < 5; j++)
                        {
                            double q = Frac(2.37*fly+.2*j);
                            V trail = d.Perp.Unit*((j-2)*48*Math.Sin(Pi*q));
                            V current = knot+d*q+trail;
                            V tail = current-d*(.12+.12*q);
                            scene.Line(43,current,tail,2.6,Warm,flame*1.71);
                            scene.Glow(43,current,39,tint,flame*1.21);
                        }
                    }
                    double chargeTime = (c-30.852-.064*i)/.165;
                    Escort(i,knot,extent*Scale(p),age,fly,e*(1-.33*wait),chargeTime);
                    if (advance > 0)
                    {
                        double width = extent*Scale(p);
                        scene.Glow(44,knot,width*2.37,tint,.45*advance);
                        scene.Glow(45,knot,width*2.23,Warm,.72*advance,width*.084,-.12);
                    }
                    Relief(layer,i == 2 ? 1 : 6+i,p,side,up,e*(1-Step(.14,.58,fly)));
                    Relief(layer,2+i,p,h*.49,normal*.49,e*(1-Step(.14,.58,fly)));
                    Star(p,.46*extent,tint,e*(.41+.49*pulse));
                    Glint(p,.21,tint,e*Pulse(.42,.11,age)*1.86);
                    double ignite = c-29.31-.61*i;
                    if (i < 2 && ignite > 0 && ignite < .69)
                    {
                        V start = View(p);
                        V hit = scene.At(blade.At(.81+.20*i,0,.078));
                        double u = Step(.0,.159,ignite);
                        V lead = Mix(start,hit,u);
                        double bite = Step(.66,.18,ignite)*(.70+.28*Math.Cos(ignite*36));
                        scene.Bolt(45,start,lead,157,4.5,851+i,c,bite*1.9,Warm);
                        scene.Glow(45,lead,201,Warm,1.49*bite);
                        scene.Glow(45,lead,411,tint,.77*bite,25);
                    }
                    if (c > 30.48 && c < 30.93)
                    {
                        double gather = Range(30.48,30.69,30.76,30.93,c);
                        V focus = scene.FocusOnBlade(c,blade);
                        V head = Mix(knot,focus,Step(30.48+.031*i,30.685,c));
                        scene.Forked(45,knot,head,161,4.81,918+i,c,gather*(1.12+.25*i),tint);
                        scene.Glow(45,head,177,tint,gather*.38);
                    }
                    Relay(i,knot,chargeTime);
                    double toward = Math.Atan2(eye.X,eye.Z)+Pi/2-a;
                    Point meet = P(toward,4.18*size,y);
                    Lightning(p,meet,341+i,((.79+.36*pressure)+2.15*spark+fly)*e,.69,2,tint: tint);
                    for (int j = 0; j < 3; j++)
                    {
                        double w = c*1.26+i*1.37+.21*j;
                        double u = Frac(w);
                        Point charge = p+(meet-p)*u+vertical*(.46*Math.Sin(Pi*u)*Math.Cos(2*i+.4*j));
                        Point end = charge+(meet-p)*(.04+.09*u);
                        double streak = flow*Math.Sin(Pi*u);
                        Bloom(At(charge,0,0),At(end,0,0),.069*pixels,tint,.66*streak);
                        Star(end,.052,Bright,streak);
                    }
                    Bloom(At(p,0,0),At(meet,0,0),.36*pixels,tint,e*(.21+.78*spark));
                    for (int j = 0; j < 4; j++)
                        Flight(toward,orbit,ground,.16,y,r*.82,(age-.24-.095*j)*1.87,Warm,e*2.1,j);
                }

                double cast = rise*(1-take)*(1-.73*relay);
                if (cast > 0)
                {
                    Point heart = new Point(0,y,0);
                    Fire(y,r*1.07,r*.93,-spin*.54,cast*(.88+.12*pressure));
                    Fire(y-.07,r*1.30,r*.84,spin*.42,cast*(.25+.43*pressure));
                    Relief(24,0,heart,P(spin+Pi/2,r*.77,0),P(spin,r*.77,0),cast);
                    Inscription(10,y+.07,r*.77,r*.073,-spin*.51,cast*.88,rise);
                    Inscription(9,y,r*1.03,r*.114,spin,cast,open);
                    Inscription(3,y-.05,r*1.171,r*.154,-spin*.77,cast*.94,Step(28.58,29.54,c));
                    Shafts(r*.98,y,2.01+.56*pressure,spin,cast*.83,Honey);
                    for (int i = 0; i < 3; i++)
                    {
                        double a = spin+Tau*i/3;
                        Point knot = P(a,r*.62,y);
                        double wave = .36+Pulse(28.61+.34*i,.19,c)+1.23*Pulse(30.11+.38*i,.31,c);
                        Glint(knot,.152,Ink,wave*cast);
                        Lightning(knot,P(a+.71,.31,y-.18),361+i,1.28*cast*wave,.51,1);
                        Arc(a,1.83,r*.752,y,.033,Honey,cast*wave,rise,.15,c*3);
                    }
                }
                Gather(-spin*.35+1.7,y);
            }

            // The woven border unravels into strands of light as each joint takes the charge.
            private void Gather(double angle, double y)
            {
                if (c < 31) return;
                for (int j = 0; j < 24; j++)
                {
                    int k = (7*j)%10;
                    double u = 1-(Arrival(k)-c)/(.45+.032*k+.050*Seq(j,2));
                    if (u <= 0 || u >= 1) continue;
                    double a = angle+(j+.5)*Tau/24;
                    Point origin = P(a,5.81,y+.055);
                    V p = View(origin);
                    double strength = Range(0,.16,.88,1,u);
                    V q = scene.DrawIn(blade,k,p,u);
                    int tint = j % 3 == 0 ? Mint : Bright;
                    scene.Glow(41,q,38,tint,1.38*strength);
                    scene.Glow(41,q,14,White,1.30*strength);
                    V prev = q;
                    for (int i = 1; i <= 9; i++)
                    {
                        V next = scene.DrawIn(blade,k,p,u-.031*i);
                        double e = strength*Step(0,.25,u)*(1-i*.09);
                        scene.Line(40,prev,next,2.1,tint,1.39*e);
                        scene.Line(40,prev,next,16,Ink,.36*e);
                        prev = next;
                    }
                    scene.Glow(41,q,119,Ink,.60*strength);
                }
            }

        }
    }
}
