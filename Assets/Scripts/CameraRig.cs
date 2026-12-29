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
                Vector3 ahead = bird.transform.forward; ahead.y = 0; ahead.Normalize();
                Vector3 side = Vector3.Cross(Vector3.up, ahead);
                transform.position = bp - ahead * (portrait ? 15f : 11f) + side * 3.5f + Vector3.up * 5f;
                Vector3 titleLook = bp + ahead * 12f - side * (portrait ? 0f : 5f) - Vector3.up * (portrait ? 5.5f : 2.5f);
                transform.rotation = Quaternion.LookRotation(titleLook - transform.position);
                cam.fieldOfView = portrait ? 62f : 52f;
                pos = transform.position; return;
            }
            Vector3 fwd = BirdController.Forward(bird.yaw, bird.pitch);
            float speedK = Mathf.InverseLerp(16, 76, bird.v);
            float dist = Mathf.Lerp(11f, 17f, speedK) + (bird.diving ? 3f : 0f);
            float walkK = bird.walkK;   // on foot: camera comes in close and low behind the hen-walking kite
            dist = Mathf.Lerp(dist, 7.5f, walkK);
            Vector3 chase = bp - fwd * dist + Vector3.up * Mathf.Lerp(Mathf.Lerp(3.2f, 2f, speedK), 2.7f, walkK) + transform.right * (-bird.roll * 1.6f);
            float high = (1f - walkK) * Mathf.InverseLerp(8f, 55f, bp.y);          // hawk's-eye: the higher you are, the more you look down
            dist += 2.5f * high; chase = bp - fwd * dist + Vector3.up * (Mathf.Lerp(Mathf.Lerp(3.2f, 2f, speedK), 2.7f, walkK) + 4.5f * high) + transform.right * (-bird.roll * 1.6f);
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
                lookTarget = bp + fwd * 14f + Vector3.down * (3f + 8f * high) * (1f - walkK);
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
