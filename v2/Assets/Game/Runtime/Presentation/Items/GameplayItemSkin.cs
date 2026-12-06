using UnityEngine;

namespace SnakeApple.Presentation.Items
{
    [CreateAssetMenu(fileName = "GameplayItemSkin", menuName = "Snake & Apple/Gameplay Item Skin")]
    public sealed class GameplayItemSkin : ScriptableObject
    {
        [Header("Food & Collectibles")]
        [SerializeField] private Sprite appleNormal;
        [SerializeField] private Sprite appleVip;
        [SerializeField] private Sprite appleShadow;
        [SerializeField] private Sprite sparkle;
        [SerializeField] private Sprite glow;

        [Header("Exit & Portals")]
        [SerializeField] private Sprite exitPortal;
        [SerializeField] private Sprite exitPortalFrame;
        [SerializeField] private Sprite exitVisibleArea;
        [SerializeField] private Sprite exitPortalRays;
        [SerializeField] private Sprite teleportBlue;
        [SerializeField] private Sprite teleportOrange;
        [Tooltip("Glowing disc drawn behind the snake; the gate rim above is drawn in front of it (V1 layers 2 and 1).")]
        [SerializeField] private Sprite teleportCoreBlue;
        [SerializeField] private Sprite teleportCoreOrange;
        [SerializeField] private Sprite teleportCorePurple;
        [Tooltip("Light streaks that fill the hidden pocket: 'back' is drawn behind the snake, 'front' over it (V1 tele_*_light_layer_2 / _1).")]
        [SerializeField] private Sprite teleportLightBlueBack;
        [SerializeField] private Sprite teleportLightBlueFront;
        [SerializeField] private Sprite teleportLightOrangeBack;
        [SerializeField] private Sprite teleportLightOrangeFront;
        [SerializeField] private Sprite teleportLightPurpleBack;
        [SerializeField] private Sprite teleportLightPurpleFront;

        [Header("Hazards")]
        [SerializeField] private Sprite spike;
        [SerializeField] private Sprite toxicAcid;
        [SerializeField] private Sprite spiderWeb;

        [Header("Movables & Bombs")]
        [SerializeField] private Sprite rock;
        [SerializeField] private Sprite bomb;
        [SerializeField] private Sprite bombRemote;

        [Header("Mechanics & Triggers")]
        [SerializeField] private Sprite slidePlatform;
        [SerializeField] private Sprite buttonReleased;
        [SerializeField] private Sprite buttonPressed;
        [SerializeField] private Sprite doorBarBlue;
        [SerializeField] private Sprite doorBarGreen;
        [SerializeField] private Sprite doorLock;
        [SerializeField] private Sprite doorLockGreen;
        [SerializeField] private Sprite laserGun;
        [SerializeField] private Sprite laserBeam;
        [Tooltip("The glowing beam itself (V1 laze_beam_new 1); laserBeam above is only the flare.")]
        [SerializeField] private Sprite laserBeamBody;

        public Sprite AppleNormal => appleNormal;
        public Sprite AppleVip => appleVip;
        public Sprite AppleShadow => appleShadow;
        public Sprite Sparkle => sparkle;
        public Sprite Glow => glow;
        public Sprite ExitPortal => exitPortal;
        public Sprite ExitVisibleArea => exitVisibleArea;
        public Sprite ExitPortalFrame => exitPortalFrame;
        public Sprite ExitPortalRays => exitPortalRays;
        public Sprite TeleportBlue => teleportBlue;
        public Sprite TeleportOrange => teleportOrange;
        public Sprite TeleportCoreBlue => teleportCoreBlue;
        public Sprite TeleportCoreOrange => teleportCoreOrange;
        public Sprite TeleportCorePurple => teleportCorePurple;
        public Sprite TeleportLightBlueBack => teleportLightBlueBack;
        public Sprite TeleportLightBlueFront => teleportLightBlueFront;
        public Sprite TeleportLightOrangeBack => teleportLightOrangeBack;
        public Sprite TeleportLightOrangeFront => teleportLightOrangeFront;
        public Sprite TeleportLightPurpleBack => teleportLightPurpleBack;
        public Sprite TeleportLightPurpleFront => teleportLightPurpleFront;
        public Sprite Spike => spike;
        public Sprite ToxicAcid => toxicAcid;
        public Sprite SpiderWeb => spiderWeb;
        public Sprite Rock => rock;
        public Sprite Bomb => bomb;
        public Sprite BombRemote => bombRemote;
        public Sprite SlidePlatform => slidePlatform;
        public Sprite ButtonReleased => buttonReleased;
        public Sprite ButtonPressed => buttonPressed;
        public Sprite DoorBarBlue => doorBarBlue;
        public Sprite DoorBarGreen => doorBarGreen;
        public Sprite DoorLock => doorLock;
        public Sprite DoorLockGreen => doorLockGreen;
        public Sprite LaserGun => laserGun;
        public Sprite LaserBeam => laserBeam;
        public Sprite LaserBeamBody => laserBeamBody;

        public bool IsConfigured => appleNormal != null && exitPortal != null && spike != null;
    }
}
