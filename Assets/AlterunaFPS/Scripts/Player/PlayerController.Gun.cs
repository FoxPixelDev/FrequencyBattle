using Alteruna;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AlterunaFPS
{
    public partial class PlayerController
    {

        [Header("Gun")]
        public Transform GunRoot;
        public Transform FirePoint;
        public IKControl IKController;
        public Animator GunAnimator;
        public LayerMask BulletCollisionLayers = ~0;
        public int GunMagazineSize = 5;
        public float GunFireTime = 0.2f;
        public float GunReloadTime = 2.35f;
        public float DistanceFromBody = 0.3f;
        public TextMeshProUGUI bulletCount;
        public TextMeshProUGUI loadCount;
        [Header("Aiming")]
        public float ZoomFov = 30f;
        public float ZoomInTime = 0.2f;
        public float ZoomOutTime = 0.18f;
        public bool shootPressed = false;
        private float _gunFireCooldown;
        private float _gunReloadCooldown;
        private int _gunMagazine;
        public int MaxReloadMagazines = 1;
        private int _currentReloadMagazines;
        public Button ShootButton;

        private float _gunBaseHeight;
        private PlayerLayer _playerLayer;
        private Transform _gunLooker;

        private void InitializeGun()
        {

            _gunBaseHeight = GunRoot.localPosition.y;
            _playerLayer = GetComponent<PlayerLayer>();
            _gunLooker = new GameObject("GunLooker").transform;
            _gunLooker.SetParent(GunRoot);
            _gunLooker.position = GunRoot.position;
            if (ShootButton == null)
                ShootButton = GameObject.Find("shootButton")?.GetComponent<Button>();

            if (ShootButton != null)
            {
                
                ShootButton.onClick.AddListener(() =>
                {
                    Debug.Log("Shoot button pressed!");
                    shootPressed = true;
                });
            }
            if (bulletCount == null)
            {
                bulletCount = GameObject.Find("BulletCountText")?.GetComponent<TextMeshProUGUI>();
            }
            if (loadCount == null)
            {
                loadCount = GameObject.Find("LoadCountText")?.GetComponent<TextMeshProUGUI>();
            }
            ResetAmmo();
            if (_playerLayer != null)
            {
                BulletCollisionLayers = _playerLayer.GetBulletCollisionMask();
                Debug.Log($"Bullet collision layers set to: {BulletCollisionLayers.value}");
            }

        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("ammo"))
            {
                _currentReloadMagazines++;
                other.gameObject.SetActive(false);
                UpdateAmmoUI();
                Debug.Log($"Picked up ammo! Total magazines: {_currentReloadMagazines}");
            }
        }
        private void ResetAmmo()
        {
            _gunMagazine = GunMagazineSize;
            _currentReloadMagazines = MaxReloadMagazines;
            UpdateAmmoUI();

        }
        private void UpdateAmmoUI()
        {
            if (bulletCount != null)
                bulletCount.text = _gunMagazine.ToString();

            if (loadCount != null)
                loadCount.text = _currentReloadMagazines.ToString();
        }

        private void GunAction(bool lockInput = false)
        {
           
            if (GunAnimator != null)
            {

                if (_firstPerson || Quaternion.Angle(_cameraTarget.rotation, GunRoot.parent.rotation) < 50)
                {

                    var camForward = _cameraTarget.forward;

                    // move the gun to follow the camera
                    var rad = GetAngleBetweenAngles(_cameraTarget.eulerAngles.y, GunRoot.parent.eulerAngles.y) * Mathf.Deg2Rad;
                    GunRoot.localPosition = new Vector3(Mathf.Sin(rad / 2f) * DistanceFromBody, _gunBaseHeight + camForward.y * DistanceFromBody * 0.95f, Mathf.Cos(rad) * DistanceFromBody);

                    // point that the gun is aiming at

                    Vector3 point;
                    // aim gun at camera target
                    if (Physics.Raycast(_cameraTarget.position + camForward, camForward, out var hit, 50f) && hit.collider.gameObject != gameObject)
                    {
                        point = hit.point;
                    }
                    else
                    {
                        // if nothing is hit, aim at a point far away
                        point = camForward * 100 + _cameraTarget.position;
                    }


                    // rotate the gun to look at the point with some smoothing
                    _gunLooker.LookAt(point);
                    GunRoot.rotation = Quaternion.Lerp(GunRoot.rotation, _gunLooker.rotation, Time.deltaTime * 10);

                }

                IKController.IkActive = true;

                // if the gun is firing or reloading, don't allow any other actions
                if ((_gunFireCooldown -= Time.deltaTime) > 0 || (_gunReloadCooldown -= Time.deltaTime) > 0)
                {
                    return;
                }

                // Only allow sending the fire command if the player is owner.
                //  Check if we have bullets OR reload magazines available
                bool hasAmmo = _gunMagazine > 0 || _currentReloadMagazines > 0;

                if (hasAmmo && (_gunMagazine > 0) && shootPressed)
                {
                    if (_offline)
                        FireBullet(0, FirePoint.position, FirePoint.forward);
                    else
                    {
                        ushort shooterId = FindObjectOfType<Alteruna.Multiplayer>()?.Me.Index ?? (ushort)0;
                        Debug.Log($"[Local] sending Fire RPC. LocalUser={shooterId} IsOwner:{_isOwner} IsHost:{_isHost}");

                        BroadcastRemoteMethod(nameof(FireBullet), shooterId, FirePoint.position, FirePoint.forward, 10f, 10f);
                        shootPressed = false;
                        return;
                    }
                }
                else if (shootPressed && !hasAmmo)
                {
                    // No ammo available - play empty click sound or show message
                    Debug.Log("No ammo available!");
                    shootPressed = false;
                }

                //  Only reload if we have reload magazines available
                if ((_reload || _gunMagazine <= 0) && _currentReloadMagazines > 0)
                {
                    GunAnimator.Play(_animIDGunReload);
                    _gunReloadCooldown = GunReloadTime;
                    _gunMagazine = GunMagazineSize;
                    _currentReloadMagazines--;
                    UpdateAmmoUI();
                }
                else if ((_reload || _gunMagazine <= 0) && _currentReloadMagazines <= 0)
                {
                    // No reload magazines available
                    Debug.Log("No reload magazines available!");
                  
                }
            }
            else
            {
                IKController.IkActive = false;
            }
        }

        [SynchronizableMethod]
        private void FireBullet(ushort senderID, Vector3 origin, Vector3 direction, float penetration = 10f, float damage = 100f)
        {
            
            //  Prevent firing if no bullets in magazine
            if (_gunMagazine <= 0)
            {
                Debug.Log("No bullets in magazine!");
                return;
            }

            // Only play animation and effects if this is our local player
            if (Avatar.IsMe)
            {
                GunAnimator.Play(_animIDGunFire);
                _gunFireCooldown = GunFireTime;
                _gunMagazine--;
                UpdateAmmoUI();
            }

            EfxManager.Instance.PlayBullet(origin, direction, 40f / 100f);

            float currentPenetration = penetration;
            float hitDistance = 40f;

            // Use the collision mask
            LayerMask actualCollisionMask = BulletCollisionLayers;
            Debug.Log($"FireBullet - Sender: {senderID}, MyID: {Avatar.Possessor.Index}, CollisionMask: {actualCollisionMask.value}");

            // Raycast with penetration
            RaycastHit[] hits = Physics.RaycastAll(origin, direction, hitDistance, actualCollisionMask);

            // Sort the hits by distance
            hits = hits.OrderBy(h => h.distance).ToArray();

            Debug.Log($"Found {hits.Length} potential hits");

            bool hasDealtDamage = false;

            for (int i = 0; i < hits.Length; i++)
            {
                RaycastHit hit = hits[i];
                GameObject hitObject = hit.collider.gameObject;

                Debug.Log($"Hit: {hitObject.name}, Layer: {hitObject.layer}, Distance: {hit.distance}");

                // Skip if hitting ourselves or our own children
                if (IsPartOfMyPlayer(hitObject))
                {
                    Debug.Log($"Skipping self-hit: {hitObject.name}");
                    continue;
                }

                // Additional check using PlayerLayer
                if (_playerLayer != null && !_playerLayer.ShouldHitObject(hitObject))
                {
                    Debug.Log($"Skipping hit based on PlayerLayer check: {hitObject.name}");
                    continue;
                }

                // Check if this is the shooter trying to damage themselves
                PlayerController hitPlayer = hitObject.GetComponentInParent<PlayerController>();
                if (hitPlayer != null && hitPlayer.Avatar != null)
                {
                    if (hitPlayer.Avatar.Possessor.Index == senderID)
                    {
                        Debug.Log($"Prevented shooter {senderID} from damaging themselves");
                        continue;
                    }
                }

                if (hit.collider.TryGetComponent(out Health target))
                {
                    // Final safety check
                    PlayerController targetPlayer = target.GetComponentInParent<PlayerController>();
                    if (targetPlayer != null && targetPlayer.Avatar != null)
                    {
                        if (targetPlayer.Avatar.Possessor.Index == senderID)
                        {
                            Debug.Log($"CRITICAL: Prevented self-damage via Health component on {target.gameObject.name}");
                            continue;
                        }
                    }

                    Debug.Log($"Applying damage from {senderID} to: {target.gameObject.name}");

                    EfxManager.Instance.PlayImpact(hit.point, hit.normal, hit.transform, target.MaterialType);

                    float distanceDamageDropoff = 10f / (hit.distance + 10f);
                    if ((currentPenetration - target.PenetrationResistance) / penetration * distanceDamageDropoff <= 0)
                    {
                        DrawLine(i, Color.red);
                        // fragmentation damage
                        target.TakeDamage(senderID, Mathf.Min(2 * currentPenetration / penetration, 1f) * damage * distanceDamageDropoff);
                        hitDistance = hit.distance;
                        hasDealtDamage = true;

                        // If penetration is not enough to go through the target, stop the bullet
                        break;
                    }

                    // penetration damage with dropoff
                    target.TakeDamage(senderID, currentPenetration / penetration * damage * distanceDamageDropoff);
                    DrawLine(i, Color.yellow);
                    hasDealtDamage = true;

                    // decreases its penetration after the projectile have exited the target
                    currentPenetration -= target.PenetrationResistance;
                }
                else
                {
                    if (hit.collider.gameObject.layer == 0) // default layer
                    {
                        EfxManager.Instance.PlayImpact(hit.point, hit.normal, hit.transform);
                        currentPenetration -= 5f;
                        DrawLine(i, Color.grey);
                    }
                    else
                    {
                        DrawLine(i, Color.black);
                    }
                }
            }

            EfxManager.Instance.PlayBullet(origin, direction, hitDistance / 100f);

            void DrawLine(int i, Color color, float duration = 1f)
            {
                if (i == 0)
                    Debug.DrawLine(origin, hits[i].point, color, duration);
                else
                    Debug.DrawLine(hits[i - 1].point, hits[i].point, color, duration);
            }
        }

        // Helper method to check if an object is part of the local player
        private bool IsPartOfMyPlayer(GameObject obj)
        {
            if (obj == null) return false;

            // Check if the object is the player itself or any of its children
            if (obj.transform.IsChildOf(transform) || obj.transform == transform)
            {
                return true;
            }

            // Additional check: if it has the same Avatar component and it's us
            Alteruna.Avatar objAvatar = obj.GetComponentInParent<Alteruna.Avatar>();
            if (objAvatar != null && Avatar != null && objAvatar.Possessor.Index == Avatar.Possessor.Index)
            {
                return true;
            }

            return false;
        }

        
        
    }
   }