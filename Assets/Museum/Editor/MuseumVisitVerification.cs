using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class MuseumVisitVerification
{
    const string Route = "Library/MuseumComparisons/visit-route.json";
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static MuseumGame game;

    sealed class WalkRoute { public Visit[] visit; }
    sealed class Visit { public string type, id; public float[][] points; }

    [MenuItem("Museum/Verify full visit in Play Mode")]
    public static void Verify()
    {
        if (!EditorApplication.isPlaying)
            throw new InvalidOperationException("Press Play in Museum before verifying the visit.");
        game = Object.FindAnyObjectByType<MuseumGame>();
        var data = JsonUtility.FromJson<MuseumData>(game.manifest.text);
        var visit = JsonConvert.DeserializeObject<WalkRoute>(File.ReadAllText(Route)).visit;
        Require((Vector3)Get("player") == new Vector3(0,1.6f,-20),"Spawn");
        Require(!(bool)Get("ticket"),"Starts without a ticket");
        Require((bool)Call("Blocked",new Vector3(0,1.6f,-7.1f)),"Entrance collider closed");
        Physics.SyncTransforms();
        int rooms = 0, inspected = 0, paintings = 0, quizzes = 0;
        bool finished = false;
        foreach (var stop in visit)
        {
            foreach (var point in stop.points)
            {
                var target = new Vector3(point[0],1.6f,-point[1]);
                var player = (Vector3)Get("player");
                var distance = target-player;
                int steps = Mathf.Max(1,Mathf.CeilToInt(distance.magnitude/.03f));
                for (int index = 0; index < steps; index++) Call("MoveHorizontal",distance/steps);
                player = (Vector3)Get("player");
                Require(Vector3.Distance(player,target)<.005f,"Walkable route to "+stop.id+" at "+target);
                game.transform.position = player;
                Call("UpdateRoom",.067f);
            }
            switch (stop.type)
            {
                case "ticket":
                    Require((bool)Call("Near",MuseumData.Position(data.talk),1.8f),"Ticket prompt range");
                    Call("Talk");
                    AdvanceGuide();
                    Press("Nanti dulu");
                    Require(!(bool)Get("doorOpen"),"Declining leaves the door closed");
                    Call("Talk"); AdvanceGuide(); Press("Beli tiket");
                    Require((bool)Get("doorOpen") && !(bool)Get("ticket"),"Door opens before dialog closes");
                    Require(!(bool)Call("Blocked",new Vector3(0,1.6f,-7.1f)),"Entrance collider released");
                    Press("Tutup");
                    Require((bool)Get("ticket"),"Ticket recorded after dialog");
                    break;
                case "room":
                    for (int frame = 0; frame < 10; frame++) Call("UpdateRoom",.05f);
                    rooms = (int)Get("rooms").GetType().GetProperty("Count").GetValue(Get("rooms"));
                    Require((bool)Get("rooms").GetType().GetMethod("Contains").Invoke(Get("rooms"),new object[]{ stop.id }),"Room dwell: "+stop.id);
                    break;
                case "exhibit":
                case "painting":
                    var target = Object.FindObjectsByType<MuseumTarget>().Single(entry=>entry.id==stop.id);
                    var ray = new Ray(game.transform.position,target.transform.position-game.transform.position);
                    Require(target.GetComponent<Collider>().Raycast(ray,out _,3.5f),"Exhibit interaction range: "+stop.id);
                    var item = data.items.Single(entry=>entry.id==stop.id);
                    Call("BeginInspect",target);
                    TickInspect(9);
                    if (item.kuis)
                    {
                        TickInspect(34);
                        Require(Count("inspected") == inspected,"Quiz pauses inspection timer");
                        Call("Escape"); TickInspect(9);
                        Call("BeginInspect",target); TickInspect(9);
                        Require((bool)Get("quizOpen"),"Cancelled quiz reopens");
                        Set("mapGuess",new Vector2((item.koordinat[1]-93)/50,(item.koordinat[0]+12.5f)/20.5f));
                        Call("DrawMap");
                        Press("Kunci tebakan");
                        Require(Count("scores")==quizzes,"Score pending until result closes");
                        Press("Lihat koleksi");
                        var scores = (IDictionary)Get("scores");
                        Require((int)scores[stop.id]==5000 && scores.Count==++quizzes,"Correct pin earns 5,000");
                    }
                    if (!item.sekunder)
                    {
                        TickInspect(20);
                        Require(Count("inspected")==inspected,"Under three seconds is not recorded");
                        TickInspect(12);
                        Require(Count("inspected")==++inspected,"Three seconds records "+stop.id);
                    }
                    else Require(Count("paintings")==++paintings,"Painting counted immediately");
                    Call("Escape"); TickInspect(9);
                    for (int frame = 0; frame < 17; frame++) Call("UpdateProgress",.1f);
                    if (inspected==17 && !finished)
                    {
                        Require(Get("mode").ToString()=="Complete" && paintings==0,"Completion before paintings");
                        Require(!(bool)Get("secretUnlocked"),"Secret still locked");
                        Press("Lanjut menjelajah");
                        finished = true;
                    }
                    break;
                case "secret":
                    Require((bool)Get("secretUnlocked"),"Secret unlock conditions");
                    Require((bool)Call("Near",new Vector3(4.2f,0,10.4f),1.6f),"Secret prompt range");
                    Call("OpenSecret");
                    Require(Get("mode").ToString()=="Secret","Secret viewer opens");
                    Press("Tutup");
                    break;
            }
        }
        Require(rooms==8 && inspected==17 && paintings==18 && quizzes==3 && finished,"Complete visit, no progress skip");
        Call("ShowPause"); Press("Lanjut");
        Require(Get("mode").ToString()=="Walk","Pause and resume");
        const string summary = "PASS: visit from spawn through ticket, 8 rooms, 17 exhibits, 3 quizzes, completion, 18 paintings, and secret. Used actual movement, dialogs, scoring and progress methods in Play Mode.";
        File.WriteAllText("Library/MuseumComparisons/unity-visit.txt",summary);
        Debug.Log(summary);
    }

    static void AdvanceGuide()
    {
        for (int index=0; index<6; index++) Press("Lanjut");
    }

    static void Press(string title)
    {
        var modal = (RectTransform)Get("modal");
        var button = modal.GetComponentsInChildren<Button>().Single(control=>control.GetComponentInChildren<Text>().text==title);
        Require(button.interactable,"Enabled button: "+title);
        button.onClick.Invoke();
    }

    static void TickInspect(int frames)
    {
        for (int index=0; index<frames && Get("mode").ToString()!="Walk"; index++)
            Call("UpdateInspect",.1f,null);
    }

    static object Get(string name) => typeof(MuseumGame).GetField(name,Private).GetValue(game);
    static void Set(string name,object value) => typeof(MuseumGame).GetField(name,Private).SetValue(game,value);
    static int Count(string name)
    {
        var collection=Get(name);
        return (int)collection.GetType().GetProperty("Count").GetValue(collection);
    }
    static object Call(string name,params object[] args) => typeof(MuseumGame).GetMethod(name,Private).Invoke(game,args);
    static void Require(bool result,string label)
    {
        if (!result) throw new InvalidOperationException("Museum visit verification failed: "+label);
    }
}

