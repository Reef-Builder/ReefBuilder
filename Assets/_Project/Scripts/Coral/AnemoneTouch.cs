using UnityEngine;

namespace ReefBuilder
{
	/// <summary>
	/// Makes an anemone using the "Custom/Anemone Sway" shader pull its tentacles in when disturbed,
	/// then slowly reopen. Call Disturb() from gameplay code, or let a trigger collider do it
	/// (a trigger only fires if the anemone or the thing touching it has a Rigidbody).
	/// </summary>
	public class AnemoneTouch : MonoBehaviour
	{
		// How fast the tentacles close (retract units per second).
		public float retractSpeed = 4f;
		// How fast they reopen once the hold time is over.
		public float relaxSpeed = 0.5f;
		// Seconds to stay closed after the last disturbance.
		public float holdTime = 1.5f;
		// Renderers to drive. Filled from children when left empty.
		public Renderer[] renderers;

		private static readonly int RetractId = Shader.PropertyToID("_Retract");

		private MaterialPropertyBlock block;
		private float retract;
		private float target;
		private float holdUntil;

		private void Awake()
		{
			if (renderers == null || renderers.Length == 0)
				renderers = GetComponentsInChildren<Renderer>();
			block = new MaterialPropertyBlock();
		}

		/// <summary>Close the anemone, or keep it closed if it already is.</summary>
		public void Disturb()
		{
			target = 1f;
			holdUntil = Time.time + holdTime;
		}

		private void OnTriggerEnter(Collider other)
		{
			Disturb();
		}

		// Tapping or clicking the anemone's collider makes it close.
		private void OnMouseDown()
		{
			Disturb();
		}

		private void Update()
		{
			if (target > 0f && Time.time >= holdUntil)
				target = 0f;

			if (Mathf.Approximately(retract, target))
				return;

			float speed = target > retract ? retractSpeed : relaxSpeed;
			retract = Mathf.MoveTowards(retract, target, speed * Time.deltaTime);
			// Ease so the motion starts and ends softly.
			float eased = Mathf.SmoothStep(0f, 1f, retract);

			foreach (Renderer r in renderers)
			{
				r.GetPropertyBlock(block);
				block.SetFloat(RetractId, eased);
				r.SetPropertyBlock(block);
			}
		}
	}
}
