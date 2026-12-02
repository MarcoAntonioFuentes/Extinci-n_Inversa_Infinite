using UnityEngine;
using ExtincionInversa.Player;

namespace ExtincionInversa.Campaign
{
    public sealed class CalderaVent : MonoBehaviour
    {
        public float radius=3;
        float ready;
        void Start(){ready=Time.time+3+Mathf.Abs(transform.position.x)%3;}
        void Update()
        {
            if(Time.timeScale<=0||Time.time<ready)return;ready=Time.time+5;
            var player=Object.FindFirstObjectByType<PlayerHealth>();
            if(!player||player.IsDead||Vector3.Distance(player.transform.position,transform.position)>radius+2)return;
            player.TakeDamage(12);CampaignVfx.Pulse(transform.position,new Color(1,.48f,.13f),radius,.8f);
        }
    }
}
