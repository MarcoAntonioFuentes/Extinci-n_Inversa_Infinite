#if TRAILER_CAPTURE
using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace ExtincionInversa.Campaign {
[DefaultExecutionOrder(3000)] public sealed class TrailerFrameExporter:MonoBehaviour {
 string folder; Camera lens; RenderTexture target; Texture2D pixels; float next; int index; StreamWriter timeline;
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Install(){
 var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"--trailer-frames");if(i<0||i+1>=args.Length)return;
 var go=new GameObject("Trailer frame exporter");DontDestroyOnLoad(go);var c=go.AddComponent<TrailerFrameExporter>();c.folder=args[i+1];c.Initialize();
 }
 void Initialize(){Application.runInBackground=true;Directory.CreateDirectory(folder);timeline=new StreamWriter(Path.Combine(folder,"timeline.csv"));timeline.WriteLine("frame,seconds,chapter,sequence,shot");
 var go=new GameObject("Trailer render lens");go.transform.SetParent(transform);lens=go.AddComponent<Camera>();lens.enabled=false;
 target=new RenderTexture(1280,720,24);target.Create();pixels=new Texture2D(1280,720,TextureFormat.RGB24,false);
 }
 void LateUpdate(){if(string.IsNullOrEmpty(folder)||!Camera.main||Time.realtimeSinceStartup<next)return;next=Time.realtimeSinceStartup+1f/15f;
 var source=Camera.main;lens.CopyFrom(source);lens.transform.SetPositionAndRotation(source.transform.position,source.transform.rotation);lens.enabled=false;lens.targetTexture=null;
 lens.GetUniversalAdditionalCameraData().renderPostProcessing=true;
 var previous=RenderTexture.active;try{RenderPipeline.SubmitRenderRequest(lens,new UniversalRenderPipeline.SingleCameraRequest{destination=target});RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,1280,720),0,0);pixels.Apply();
 File.WriteAllBytes(Path.Combine(folder,index.ToString("D6")+".jpg"),pixels.EncodeToJPG(91));
 var cine=CampaignCinematics.Instance;timeline.WriteLine(index+","+Time.realtimeSinceStartup.ToString("F3",System.Globalization.CultureInfo.InvariantCulture)+","+(CampaignDirector.Instance?CampaignDirector.Instance.Chapter:-1)+","+(CampaignCinematics.IsPlaying?cine.SequenceName:"JUEGO")+","+(cine?cine.ShotIndex:-1));timeline.Flush();index++;
 }finally{RenderTexture.active=previous;}}
 void OnDestroy(){timeline?.Dispose();if(target){target.Release();Destroy(target);}if(pixels)Destroy(pixels);}
}}
#endif