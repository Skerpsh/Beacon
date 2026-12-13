using System;
using Beacon.Player;
using Beacon.World;
using UnityEngine;

namespace Beacon.Navigation
{
    public readonly struct BearingReading
    {
        /// <summary>Charted tower the bearing was taken from, or null if taken from an unknown spot.</summary>
        public readonly Tower Origin;
        public readonly float Heading;
        /// <summary>Tower whose light lay on the bearing, if any.</summary>
        public readonly Tower Sighted;

        public BearingReading(Tower origin, float heading, Tower sighted)
        {
            Origin = origin;
            Heading = heading;
            Sighted = sighted;
        }
    }

    /// <summary>
    /// Card compass held low in the hand: the card turns so N points north, the red index shows your heading.
    /// Left click takes a bearing; from the deck of a charted tower it is plotted on the map in pencil.
    /// </summary>
    public sealed class HeldCompass : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] PlayerInputReader input;
        [SerializeField] Transform view;
        [SerializeField] Transform body;
        [SerializeField] Transform card;
        [SerializeField] Renderer cardFace;
        [SerializeField] PaperMap paper;
        [SerializeField] HeldMap map;
        [SerializeField] HeldPhone phone;
        [SerializeField] Flashlight flashlight;
        [SerializeField] DayNightCycle cycle;

        [SerializeField] Vector3 raisedPosition = new(0.1f, -0.15f, 0.3f);
        [SerializeField] Vector3 loweredPosition = new(0.15f, -0.5f, 0.25f);
        [SerializeField] float raiseSpeed = 5f;
        [Tooltip("How close (degrees) a light must be to the bearing to count as sighted.")]
        [SerializeField] float sightTolerance = 3f;
        [Tooltip("How close (meters, horizontally) you must stand to a tower to plot from it.")]
        [SerializeField] float deckRadius = 6f;

        float raise;
        float cardHeading;
        float wobble;
        MaterialPropertyBlock block;
        Fatigue fatigue;

        public static event Action<BearingReading> BearingTaken;

        public bool IsRaised { get; private set; }
        /// <summary>What Oskar reads off the card: tired hands shake it by a few degrees.</summary>
        public float Heading => Mathf.Repeat(Bearing.Heading(view.forward) + wobble, 360f);

        void Awake()
        {
            block = new MaterialPropertyBlock();
            body.gameObject.SetActive(false);
            fatigue = GetComponentInParent<Fatigue>();
        }

        public void Lower() => IsRaised = false;

        void Update()
        {
            if (input.CompassPressed)
            {
                IsRaised = !IsRaised;
                if (IsRaised)
                {
                    map.Lower();
                    phone.Lower();
                }
            }

            float tremor = fatigue != null ? fatigue.Tremor : 0f;
            wobble = tremor * 6f * (Mathf.PerlinNoise(Time.time * 2.5f, 0.37f) * 2f - 1f);

            raise = Mathf.MoveTowards(raise, IsRaised ? 1f : 0f, raiseSpeed * Time.deltaTime);
            body.gameObject.SetActive(raise > 0.001f);
            if (raise <= 0.001f) return;
            body.localPosition = Vector3.Lerp(loweredPosition, raisedPosition, Mathf.SmoothStep(0f, 1f, raise));

            // The card is damped like a real liquid-filled compass.
            cardHeading = Mathf.LerpAngle(cardHeading, Heading, 1f - Mathf.Exp(-6f * Time.deltaTime));
            card.localRotation = Quaternion.Euler(0f, -cardHeading, 0f);

            float light = flashlight.IsOn ? PaperMap.LitBrightness : Mathf.Lerp(0.08f, PaperMap.LitBrightness, cycle.Daylight);
            cardFace.GetPropertyBlock(block);
            block.SetColor(BaseColorId, new Color(light, light, light, 1f));
            cardFace.SetPropertyBlock(block);

            if (IsRaised && input.PrimaryPressed) TakeBearing();
        }

        void TakeBearing()
        {
            float heading = Heading;
            var position = view.position;

            Tower origin = null;
            foreach (var tower in Tower.All)
            {
                var offset = tower.transform.position - position;
                offset.y = 0f;
                if (tower.Listed && tower.Climbable && offset.magnitude < deckRadius && position.y > tower.DeckY - 0.5f)
                    origin = tower;
            }

            Tower sighted = null;
            float best = sightTolerance;
            foreach (var tower in Tower.All)
            {
                if (tower == origin) continue;
                float error = Mathf.Abs(Mathf.DeltaAngle(Bearing.Between(position, tower.transform.position), heading));
                if (error >= best) continue;
                best = error;
                sighted = tower;
            }

            if (origin != null) Plot(origin, heading);
            BearingTaken?.Invoke(new BearingReading(origin, heading, sighted));
        }

        void Plot(Tower origin, float heading)
        {
            var start = paper.WorldToMap(origin.transform.position);
            var direction = Bearing.MapDirection(heading);
            var side = new Vector2(direction.y, -direction.x);
            paper.Line(start, start + direction * 0.75f);
            paper.Label(start + direction * 0.07f + side * 0.022f, Bearing.Format(heading));
        }
    }
}
