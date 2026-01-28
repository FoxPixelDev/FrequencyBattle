using Alteruna;
using UnityEngine;

namespace AlterunaFPS
{
    public class PlayerLayer : AttributesSync
    {
        public Alteruna.Avatar avatar;

        [Header("Layer Settings")]
        [SerializeField] private LayerMask environmentLayers = 1 << 0; // Default layer
        [SerializeField] private int playerSelfLayer = 8;
        [SerializeField] private int playerOtherLayer = 9;
        [SerializeField] private int bulletLayer =7; 

        private void Start()
        {
            if (avatar == null)
            {
                avatar = GetComponent<Alteruna.Avatar>();
            }

            if (avatar == null)
            {
                Debug.LogError("Avatar is not found in PlayerLayer!");
                return;
            }

            if (avatar.IsMe)
            {
                // Local player - set to self layer
                SetLayerRecursively(gameObject, playerSelfLayer);
                Debug.Log($"Local player {avatar.Possessor.Index} set to layer: {LayerMask.LayerToName(playerSelfLayer)}");
            }
            else
            {
                // Remote player - set to other layer
                SetLayerRecursively(gameObject, playerOtherLayer);
                Debug.Log($"Remote player {avatar.Possessor.Index} set to layer: {LayerMask.LayerToName(playerOtherLayer)}");
            }
        }

        private void SetLayerRecursively(GameObject obj, int layer)
        {
            if (obj == null) return;

            // Don't change layer of bullet-related objects
            if (obj.CompareTag("Bullet") || obj.layer == bulletLayer)
                return;

            obj.layer = layer;
            foreach (Transform child in obj.transform)
            {
                if (child != null)
                    SetLayerRecursively(child.gameObject, layer);
            }
        }

        public LayerMask GetBulletCollisionMask()
        {
            
            LayerMask mask = ~0;

            // Remove the player's own layer based on whether it's local or remote
            if (avatar.IsMe)
            {
                // Local player: exclude self layer (8) and bullet layer (7)
                mask &= ~(1 << playerSelfLayer);
            }
            else
            {
                // Remote player: exclude other player layer (9) and bullet layer (7)
                mask &= ~(1 << playerOtherLayer);
            }

            // Always exclude the bullet layer
            mask &= ~(1 << bulletLayer);

            Debug.Log($"Bullet collision mask for player {avatar.Possessor.Index}: {mask.value}");
            return mask;
        }

       
        public bool ShouldHitObject(GameObject hitObject)
        {
            if (hitObject == null) return false;

            // Don't hit ourselves
            if (hitObject.transform.IsChildOf(transform) || hitObject.transform == transform)
                return false;

            // Don't hit objects with the same avatar
            Alteruna.Avatar hitAvatar = hitObject.GetComponentInParent<Alteruna.Avatar>();
            if (hitAvatar != null && avatar != null &&
                hitAvatar.Possessor.Index == avatar.Possessor.Index)
                return false;

            return true;
        }
    }
}