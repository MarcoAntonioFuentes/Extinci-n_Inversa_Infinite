using UnityEngine;

public sealed class MainMenuAmbience : MonoBehaviour
{
    public Transform guardian;
    public Vector3 focus = new Vector3(0,1.4f,0);
    Vector3 cameraRest, guardianRest;
    Quaternion guardianRotation;
    void Start(){cameraRest=transform.position;if(guardian){guardianRest=guardian.localPosition;guardianRotation=guardian.localRotation;}}
    void Update(){float t=Time.unscaledTime;
        transform.position=cameraRest+new Vector3(Mathf.Sin(t*.12f)*.14f,Mathf.Sin(t*.17f)*.04f,0);
        transform.LookAt(focus);
        if(guardian){guardian.localPosition=guardianRest+Vector3.up*Mathf.Sin(t*1.4f)*.008f;guardian.localRotation=guardianRotation*Quaternion.Euler(0,Mathf.Sin(t*.35f)*1.2f,Mathf.Sin(t*.7f)*.3f);}
    }
    void OnDisable(){if(guardian){guardian.localPosition=guardianRest;guardian.localRotation=guardianRotation;}}
}
