using System;
using System.IO;
using System.Xml;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;

static class Tests {
    static void Check(bool ok,string what) {
        if (!ok) throw new Exception(what);
    }
    static void Snapshot(Scene scene, Round round, string name, bool pad) {
        scene.Draw(round, .4, pad, false);
        using (var frame = new Bitmap(960,540))
        using (var g = Graphics.FromImage(frame)) {
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(scene.Canvas,0,0,960,540);
            frame.Save("checks/"+name+".png",ImageFormat.Png);
        }
    }
    static void Pad() {
        var pad = new Controller();
        Console.WriteLine("XInput hardware detected = "+(pad.Poll(0)>=0 && pad.Connected));
        pad = new Controller();
        Check(Marshal.SizeOf(typeof(Controller.State))==16,"XInput struct");
        var inputs = new[] {new Controller.State{ Buttons=256 },new Controller.State{LT=255},
            new Controller.State{ Buttons=512 },new Controller.State{RT=255},
            new Controller.State{ Buttons=16 },new Controller.State{ Buttons=32 }};
        for (int i=0;i<6;i++) {
            int edge=pad.Edges(inputs[i]);
            Check(edge==(1<<i),"pad button "+i);
            if (i<4) Check(Controller.Select(3-i,edge)==i,"lane mapping");
            Check(pad.Edges(inputs[i])==0,"held");
            pad.Edges(new Controller.State());
        }
        Check(Controller.Select(0,pad.Edges(new Controller.State{Buttons=10}))==3,"D-pad");
        Check(Controller.Select(3,pad.Edges(new Controller.State{LX=-25000,LY=25000}))==0,"stick");
        Check(pad.Edges(new Controller.State{LT=100})==2,"trigger");
        pad.Edges(new Controller.State{LT=45});
        Check(pad.Edges(new Controller.State{LT=75})==0,"trigger noise");
        var xml = new XmlDocument();
        xml.Load("NuPogodi.gamecontroller.amgp");
        string[] paths={"button[@index='10']","trigger[@index='1']/triggerbutton[@index='2']",
            "button[@index='11']","trigger[@index='2']/triggerbutton[@index='2']","button[@index='7']","button[@index='5']"};
        for (int i=0;i<paths.Length;i++) {
            var code=xml.SelectSingleNode("//set[@index='1']/"+paths[i]+"/slots/slot/code");
            Check(Convert.ToInt32(code.InnerText,16)=="QAPL12"[i],"browser profile");
        }
    }
    [STAThread] static void Main() {
        try {
            Pad();
            var round=new Round(new Random(34));
            int stored=0;
            round.Store = score=>stored=score;
            using (var scene=new Scene()) {
                Snapshot(scene,round,"Title",true);
                scene.Draw(round,1.9,false,false); scene.Canvas.Save("checks/Lower.png",ImageFormat.Png);
                round.StartOrPause();
                for(int i=0;i<130;i++) round.Step(1.0/60);
                Snapshot(scene,round,"Playing",false);
                round.StartOrPause();
                double age=round.Eggs[0].Age;
                round.Step(5);
                Check(round.Eggs[0].Age==age,"pause");
                Snapshot(scene,round,"Pause",true);
                round.StartOrPause();
                for(int i=0;i<2000 && round.State==ScreenState.Playing;i++) {
                    if(round.Eggs.Count>0) round.Aim(round.Eggs[0].Lane^1);
                    round.Step(1.0/60);
                }
                Check(round.Lives==0 && round.State==ScreenState.GameOver,"game over");
                Snapshot(scene,round,"End",false);
                round.StartOrPause();
                Check(round.Lives==3 && round.Score==0 && round.Eggs.Count==0,"retry");
                double last=0;
                int catches=0;
                for(int i=0;i<30000 && catches<500;i++) {
                    if(round.Eggs.Count>0) round.Aim(round.Eggs[0].Lane);
                    if (catches==1) round.Aim(round.Lane^1);
                    int score = round.Score, lives = round.Lives;
                    round.Step(1.0/60);
                    if (score==round.Score && lives==round.Lives) continue;
                    catches++;
                    Check(round.Elapsed-last>.37,"spacing");
                    last = round.Elapsed;
                    if(catches==2) Check(round.Lives==2 && round.Streak==0,"streak reset");
                    if(catches==7) Check(round.Points==3,"streak bonus");
                    if(catches==10) Check(round.Healed && round.Lives==3 && round.Points==5,"gold");
                    if(catches==55) Snapshot(scene,round,"Fast",true);
                }
                Check(catches==500 && stored==round.Score && round.Best==stored,"long play + best");
            }
            using (var game=new Game())
            using (var canvas=new Bitmap(game.Width,game.Height)) {
                game.DrawToBitmap(canvas,new Rectangle(0,0,game.Width,game.Height));
            }
            Console.WriteLine("Input, browser mapping, round, high score callback, rendering and window checks passed.");
        } catch(Exception e) { Console.Error.WriteLine(e); Environment.ExitCode=1; }
    }
}
