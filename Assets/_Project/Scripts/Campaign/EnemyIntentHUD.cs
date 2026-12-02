using UnityEngine;
namespace ExtincionInversa.Campaign
{
    public sealed class EnemyIntentHUD:MonoBehaviour
    {
        Texture2D ring;GUIStyle label;
        void Start(){
            ring=new Texture2D(64,64,TextureFormat.RGBA32,false);
            var colors=new Color[64*64];
            for(int y=0;y<64;y++)for(int x=0;x<64;x++){
                float r=Vector2.Distance(new Vector2(x,y),new Vector2(31.5f,31.5f))/32;
                colors[y*64+x]=new Color(1,1,1,r>.73f&&r<.94f?Mathf.Clamp01((.94f-r)*30)*Mathf.Clamp01((r-.73f)*30):0);
            }
            ring.SetPixels(colors);ring.Apply();label=new GUIStyle{fontSize=12,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,normal={textColor=Color.white}};
        }
        void OnGUI(){
            if(!ring||Time.timeScale<=0||!Camera.main)return;
            if(CampaignDirector.Instance&&(CampaignDirector.Instance.Intermission||CampaignDirector.Instance.Loading))return;
            GUI.matrix=Matrix4x4.identity;GUI.depth=-850;int shown=0;
            foreach(var enemy in RegionalEnemy.Active){
                if(!enemy||Vector3.Distance(transform.position,enemy.transform.position)>23)continue;
                var health=enemy.GetComponent<ExtincionInversa.Enemies.EnemyHealth>();if(!health||health.IsPurified)continue;
                bool armor=enemy.IsMachine&&!enemy.boss&&!enemy.IsPreparing&&Vector3.Distance(transform.position,enemy.transform.position)<13;
                if(!armor&&(!enemy.IsPreparing||enemy.IsStunned))continue;
                var collider=enemy.GetComponent<Collider>();Vector3 point=collider?collider.bounds.center+Vector3.up*(collider.bounds.extents.y+.35f):enemy.transform.position+Vector3.up*2.2f;
                var v=Camera.main.WorldToViewportPoint(point);if(v.z<=0||v.x<0||v.x>1||v.y<0||v.y>1)continue;
                if(armor){label.normal.textColor=enemy.IsArmorOpen?new Color(.5f,1,.7f):new Color(1,.77f,.3f);GUI.Label(new Rect(v.x*Screen.width-125,(1-v.y)*Screen.height,250,38),enemy.IsArmorOpen?"NÚCLEO EXPUESTO · ATACA":"BLINDAJE · USA ESPINAS [2]",label);label.normal.textColor=Color.white;continue;}
                bool danger=enemy.boss||enemy.AttackIsCharge;float size=Mathf.Lerp(48,30,enemy.WindupProgress);
                float x=v.x*Screen.width,y=(1-v.y)*Screen.height;
                GUI.color=danger?new Color(1,.23f,.15f,.95f):new Color(1,.78f,.25f,.95f);
                GUI.DrawTexture(new Rect(x-size/2,y-size/2,size,size),ring);
                GUI.color=Color.white;GUI.Label(new Rect(x-70,y+size*.5f,140,22),danger?"¡ESQUIVA!":"C · DESVÍA",label);
                if(++shown>=6)break;
            }
        }
        void OnDestroy(){if(ring)Destroy(ring);}
    }
}