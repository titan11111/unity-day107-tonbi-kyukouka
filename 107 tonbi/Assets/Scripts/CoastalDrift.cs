using UnityEngine;
namespace Tonbi
{
    public class CoastalDrift : MonoBehaviour
    {
        public float amplitude=.2f;
        Vector3 origin;
        void Start(){origin=transform.position;}
        void Update(){transform.position=origin+Vector3.up*Mathf.Sin(Time.time*1.4f+origin.x)*amplitude; transform.rotation=Quaternion.Euler(Mathf.Sin(Time.time+origin.x)*2,transform.eulerAngles.y,Mathf.Sin(Time.time*.8f+origin.z)*3);}
    }
}
