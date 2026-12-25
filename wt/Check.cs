using System;
using System.Threading;
using System.Runtime.InteropServices;
using FlyingSwordTrail;
class Check {
 [DllImport("user32.dll")] static extern void keybd_event(byte key,byte scan,uint flags,UIntPtr extra);
 [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
 static void Key(byte key,bool down) {
  keybd_event(key,0,down?0u:2u,UIntPtr.Zero);
  for(int i=0;i<60;i++) {
   if(((GetAsyncKeyState(key)&0x8000)!=0)==down)return;
   Thread.Sleep(5);
  }
  throw new Exception("Native key transition failed: "+key+" "+down);
 }
 static int fails;
 static void Expect(string name,bool ok) {
  Console.WriteLine((ok?"PASS ":"FAIL ")+name);
  if(!ok)fails++;
 }
 static void Esc(SwordTrailEngine engine,double now) {
  Key(27,true);
  try { engine.StepPhysics(now); } finally { Key(27,false); }
 }
 static void Circles(SwordTrailEngine engine,double now) {
  for (int i=0;i<=100;i++){
   double a=i/30.0*2*Math.PI;
   engine.OnMouseMove((int)(700+110*Math.Cos(a)),(int)(420+105*Math.Sin(a)),now+0.02*i);
  }
  engine.StepPhysics(now+2.0);
 }
 [STAThread] static int Main(string[] args) {
  var e=new SwordTrailEngine(args[0]);
  Esc(e,1);
  Expect("idle ESC does not activate any effect",!e.HasActiveContent && e.Enabled && e.CircleDetector.Enabled);
  double t=5;
  foreach(ArrayFormation f in Enum.GetValues(typeof(ArrayFormation))) {
   e.SelectedFormation=f;
   e.TriggerSwordArrayAt(600,400,t);
   Key(65,true);
   try { e.StepPhysics(t+0.3); } finally {Key(65,false);}
   Expect(f+" active with other key",e.ArrayEffect.IsActive && e.HasActiveContent);
   Esc(e,t+1.2);
   Expect(f+" ESC immediately clears array and content",!e.ArrayEffect.IsActive && !e.HasActiveContent);
   e.TriggerSwordArrayAt(600,400,t+1.3);
   e.StepPhysics(t+1.4);
   Expect(f+" menu retrigger after release",e.ArrayEffect.IsActive);
   e.StepPhysics(t+1.3+e.ArrayEffect.Duration-0.03);
   Expect(f+" still active until original end",e.ArrayEffect.IsActive);
   e.StepPhysics(t+1.3+e.ArrayEffect.Duration+0.03);
   Expect(f+" natural end",!e.ArrayEffect.IsActive && !e.HasActiveContent);
   Circles(e,t+10);
   Expect(f+" gesture activation",e.ArrayEffect.IsActive);
   Esc(e,t+12.01);
   Expect(f+" ESC preserves trail and settings",!e.ArrayEffect.IsActive && e.HasActiveContent && e.Enabled && e.CircleDetector.Enabled && e.SelectedFormation==f);
   e.StepPhysics(t+13.2);
   Expect(f+" no residual visuals",!e.HasActiveContent);
   t+=25;
  }
  e.CircleDetector.Enabled=false;
  e.Enabled=false;
  e.TriggerSwordArrayAt(600,400,t);
  e.StepPhysics(t+0.1);
  Expect("menu activation with trail and gestures off",e.ArrayEffect.IsActive && e.HasActiveContent);
  Esc(e,t+0.2);
  Expect("ESC with trail and gestures off",!e.HasActiveContent && !e.ArrayEffect.IsActive && !e.Enabled && !e.CircleDetector.Enabled);
  Console.WriteLine("Failures "+fails);return fails==0?0:1;
 }
}
