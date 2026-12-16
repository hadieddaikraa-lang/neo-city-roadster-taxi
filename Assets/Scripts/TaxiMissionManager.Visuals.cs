using UnityEngine;

namespace NeonKouba
{
    public sealed partial class TaxiMissionManager
    {
        private void AnimatePads(float dt)
        {
            for (int i = 0; i < _pads.Count; i++)
            {
                PadVisual pad = _pads[i];
                if (pad.hasWaitingPassenger && pad.passengerGo != null)
                {
                    float bob = Mathf.Sin(Time.time * 4.5f + i) * 0.25f;
                    pad.passengerGo.transform.localPosition = new Vector3(2.8f, 0.5f + bob, 0f);
                    pad.passengerGo.transform.Rotate(Vector3.up, 60f * dt);
                }
                if (pad.goldBeacon != null && pad.isDropoffTarget)
                {
                    float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.14f;
                    pad.goldBeacon.transform.localScale = new Vector3(pulse * 5.2f, 110f, pulse * 5.2f);
                }
            }
        }

        private void UpdateNearestPickupObjective()
        {
            if (player == null) return;
            Vector3 pPos = player.transform.position;
            float bestDist = float.MaxValue;
            for (int i = 0; i < _pads.Count; i++)
            {
                if (!_pads[i].hasWaitingPassenger) continue;
                float d = (pPos - _pads[i].stop.position).sqrMagnitude;
                if (d >= bestDist) continue;
                bestDist = d;
                CurrentObjectivePosition = _pads[i].stop.position;
                CurrentObjectiveTier = _pads[i].stop.tier;
            }
        }

        private void BuildPadVisuals()
        {
            if (city == null || city.stops == null) return;
            var padsRoot = new GameObject("TaxiStops_Root").transform;
            padsRoot.SetParent(transform, false);
            for (int i = 0; i < city.stops.Count; i++)
                BuildSinglePadVisual(city.stops[i], padsRoot, i);
        }

        private void BuildSinglePadVisual(TaxiStopInfo s, Transform padsRoot, int index)
        {
            var go = new GameObject($"Stop_{index}_{s.stopName}");
            go.transform.SetParent(padsRoot, false);
            go.transform.position = s.position;

            InstantiatePadBase(go.transform);
            if (stopShelterModel != null)
            {
                var shelter = Instantiate(stopShelterModel, go.transform, false);
                shelter.transform.localPosition = new Vector3(5.6f, 0f, 0f);
                shelter.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                if (palette != null) palette.ApplyToHierarchy(shelter);
            }

            GameObject pax = InstantiatePassengerVisual(go.transform);
            GameObject cyanCol = CreateBeaconColumn(go.transform, "CyanBeacon", palette != null ? palette.neonCyan : null, 3.2f, 90f);
            cyanCol.SetActive(false);
            GameObject goldCol = CreateBeaconColumn(go.transform, "GoldBeacon", palette != null ? palette.neonYellow : null, 5.2f, 110f);
            goldCol.SetActive(false);

            _pads.Add(new PadVisual { stop = s, root = go, passengerGo = pax, cyanBeacon = cyanCol, goldBeacon = goldCol });
        }

        private void InstantiatePadBase(Transform parent)
        {
            if (landingPadModel != null)
            {
                var padMesh = Instantiate(landingPadModel, parent, false);
                if (palette != null) palette.ApplyToHierarchy(padMesh);
                return;
            }
            var cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(cyl.GetComponent<Collider>());
            cyl.transform.SetParent(parent, false);
            cyl.transform.localScale = new Vector3(9f, 0.3f, 9f);
        }

        private GameObject InstantiatePassengerVisual(Transform parent)
        {
            GameObject pax;
            if (passengerModel != null)
            {
                pax = Instantiate(passengerModel, parent, false);
                pax.transform.localScale = Vector3.one * 1.45f;
                if (palette != null) palette.ApplyToHierarchy(pax);
            }
            else
            {
                pax = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Destroy(pax.GetComponent<Collider>());
                pax.transform.SetParent(parent, false);
            }
            pax.transform.localPosition = new Vector3(2.8f, 0.5f, 0f);
            pax.SetActive(false);
            return pax;
        }

        private static GameObject CreateBeaconColumn(Transform parent, string name, Material mat, float width, float height)
        {
            var col = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            col.name = name;
            Destroy(col.GetComponent<Collider>());
            col.transform.SetParent(parent, false);
            col.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);
            col.transform.localScale = new Vector3(width, height * 0.5f, width);
            var mr = col.GetComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (mat != null) mr.sharedMaterial = mat;
            return col;
        }

        private void SetPadState(int idx, bool waiting, bool dropoff)
        {
            PadVisual p = _pads[idx];
            p.hasWaitingPassenger = waiting;
            p.isDropoffTarget = dropoff;
            if (p.passengerGo != null) p.passengerGo.SetActive(waiting);
            if (p.cyanBeacon != null) p.cyanBeacon.SetActive(waiting);
            if (p.goldBeacon != null) p.goldBeacon.SetActive(dropoff);
            _pads[idx] = p;
        }

        private void Build3DFloatingArrow()
        {
            var root = new GameObject("CrazyTaxi_3DArrow");
            _arrowRoot = root.transform;
            var shaft = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(shaft.GetComponent<Collider>());
            shaft.transform.SetParent(_arrowRoot, false);
            shaft.transform.localPosition = new Vector3(0f, 0f, -0.45f);
            shaft.transform.localScale = new Vector3(0.45f, 0.25f, 1.3f);

            var head = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(head.GetComponent<Collider>());
            head.transform.SetParent(_arrowRoot, false);
            head.transform.localPosition = new Vector3(0f, 0f, 0.45f);
            head.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            head.transform.localScale = new Vector3(0.95f, 0.28f, 0.95f);

            Material mat = palette != null ? palette.neonYellow : null;
            if (mat != null)
            {
                shaft.GetComponent<MeshRenderer>().sharedMaterial = mat;
                head.GetComponent<MeshRenderer>().sharedMaterial = mat;
            }
            _arrowRoot.gameObject.SetActive(false);
        }

        private void Update3DArrow(Vector3 playerPos, float dt)
        {
            if (_arrowRoot == null) return;
            _arrowRoot.gameObject.SetActive(ShiftActive);
            if (!ShiftActive) return;

            Vector3 anchor = playerPos + Vector3.up * 3.1f + player.transform.forward * 1.4f;
            _arrowRoot.position = anchor;
            Vector3 dir = CurrentObjectivePosition - anchor;
            if (dir.sqrMagnitude > 1f)
                _arrowRoot.rotation = Quaternion.Slerp(_arrowRoot.rotation, Quaternion.LookRotation(dir.normalized, Vector3.up), 1f - Mathf.Exp(-12f * dt));
        }
    }
}
