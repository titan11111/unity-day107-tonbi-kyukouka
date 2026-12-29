using UnityEngine;

namespace Tonbi
{
    /// <summary>Chase camera with speed-based FOV/pull-back, dive look-ahead, and the snatch cinematic (slow-mo + fixed close-up camera).</summary>
    [RequireComponent(typeof(Camera))]
    public class CameraRig : MonoBehaviour
    {
        public float timeScale = 1f, zoom;
        Camera cam; Vector3 pos, lookTarget; float shake, grabCine; HumanAI cineHuman; Vector3 cineCP; bool cineLock;

        void Awake() { cam = GetComponent<Camera>(); }
        public void Snap() { pos = transform.position; zoom = 0; timeScale = 1; grabCine = 0; cineLock = false; }
        public void Shake(float s) { shake = Mathf.Max(shake, s); }

        public void OnSnatch(HumanAI h, BirdController bird)
        {
            grabCine = 0.95f; cineHuman = h; cineLock = false; Shake(0.25f);
        }

        public void UpdateCine(float rdt)
        {
            if (grabCine > 0) { grabCine -= rdt; zoom = Mathf.MoveTowards(zoom, 1, rdt * 9f); timeScale = Mathf.Lerp(timeScale, 0.18f, Mathf.Min(1, rdt * 14)); }
            else { zoom = Mathf.MoveTowards(zoom, 0, rdt * 3f); timeScale = Mathf.Lerp(timeScale, 1f, Mathf.Min(1, rdt * 5)); if (zoom <= 0.01f) cineLock = false; }
        }

        public void UpdateCamera(float rdt, BirdController bird, GameManager gm)
        {
            Vector3 bp = bird.transform.position;
            if (!gm.hasRun && gm.GetComponent<CoastalPresentation>())
            {
                bool portrait = cam.aspect < 1.1f;
                Vector3 eye = bp + new Vector3(7.5f + Mathf.Sin(Time.time * .11f) * .55f, 2.7f, 11.5f);
                Vector3 right = Vector3.Cross(Vector3.up, (bp-eye).normalized).normalized;
                Vector3 target = bp - (portrait ? Vector3.up * 1.1f : right * 2.3f);
                transform.position = Vector3.Lerp(transform.position, eye, Mathf.Min(1,rdt*3));
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(target-transform.position), Mathf.Min(1,rdt*3));
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, portrait ? 47 : 40, Mathf.Min(1,rdt*3));
                pos = transform.position; return;
            }
            Vector3 fwd = BirdController.Forward(bird.yaw, bird.pitch);
            float speedK = Mathf.InverseLerp(16, 76, bird.v);
            float dist = Mathf.Lerp(11f, 17f, speedK) + (bird.diving ? 3f : 0f);
            float walkK = bird.walkK;   // on foot: camera comes in close and low behind the hen-walking kite
            dist = Mathf.Lerp(dist, 7.5f, walkK);
            Vector3 chase = bp - fwd * dist + Vector3.up * Mathf.Lerp(Mathf.Lerp(3.2f, 2f, speedK), 2.7f, walkK) + transform.right * (-bird.roll * 1.6f);
            if (zoom > 0.02f && cineHuman)
            {
                if (!cineLock) { cineLock = true; Vector3 side = Vector3.Cross(Vector3.up, fwd).normalized; cineCP = cineHuman.transform.position + Vector3.up * 2.2f + side * 7f - fwd * 6f; }
                pos = Vector3.Lerp(pos, cineCP, Mathf.Min(1, rdt * 10));
                lookTarget = Vector3.Lerp(cineHuman.transform.position + Vector3.up * 2.0f, lookTarget, 0.0f);
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 38f, Mathf.Min(1, rdt * 8));
            }
            else
            {
                pos = Vector3.Lerp(pos, chase, Mathf.Min(1, rdt * 6f));
                lookTarget = bp + fwd * 14f;
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 65f + speedK * 14f + (bird.diving ? 8f : 0f), Mathf.Min(1, rdt * 5));
            }
            shake = Mathf.Max(0, shake - rdt * 2.2f);
            Vector3 sh = Random.insideUnitSphere * (shake * 0.35f + (bird.diving ? speedK * 0.04f : 0f));
            transform.position = pos + sh;
            Quaternion look = Quaternion.LookRotation((lookTarget - transform.position).normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, look * Quaternion.Euler(0, 0, -bird.roll * Mathf.Rad2Deg * 0.35f), Mathf.Min(1, rdt * 9));
        }
    }
}
