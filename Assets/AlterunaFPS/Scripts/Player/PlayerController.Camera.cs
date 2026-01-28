using UnityEngine;

namespace AlterunaFPS
{
	public partial class PlayerController
	{
		
		[Header("Cinemachine"), SerializeField]
		private bool _firstPerson = true;
		
		[Tooltip("The follow target set in the Cinemachine Virtual Camera that the camera will follow while in first person mode")]
		public Transform FirstPersonCameraTarget;
		
		[Tooltip("The follow target set in the Cinemachine Virtual Camera that the camera will follow while in third person mode")]
		public Transform ThirdPersonCameraTarget;

		[Tooltip("How far in degrees can you move the camera up")]
		public float TopClamp = 70.0f;

		[Tooltip("How far in degrees can you move the camera down")]
		public float BottomClamp = -30.0f;

		[Tooltip("Additional degrees to override the camera. Useful for fine tuning camera position when locked")]
		public float CameraAngleOverride = 0.0f;

		[Tooltip("For locking the camera position on all axis")]
		public bool LockCameraPosition = false;
		
		[Range(0f, 0.4f)]
		public float FirstPersonCameraRotationSmoothing = 0.3f;
        [HideInInspector]
        public Joystick lookJoystick;
      
        private bool _defaultCamera;
		
		private float _cinemachineTargetYaw;
		private float _cinemachineTargetPitch;
		private float _bodyRotate = 0f;
		
		private Transform _cameraTarget;
		
		public bool FirstPerson
		{
			get => _firstPerson;
			set
			{
				if (_firstPerson == value) return;
				SetFirstPerson(value);
			}
		}

		private void InitializeCamera()
		{
			_cameraTarget = _firstPerson ? FirstPersonCameraTarget : ThirdPersonCameraTarget;
			
			if (_isOwner)
			{
				CinemachineVirtualCameraInstance.Instance.Follow(_cameraTarget);
				CinemachineVirtualCameraInstance.Instance.FirstPerson = _firstPerson;
			}
			
			_defaultCamera = _firstPerson;
			_cinemachineTargetYaw = _cameraTarget.rotation.eulerAngles.y;
		}
		
		private void SetFirstPerson(bool value)
		{
			_firstPerson = value;
			if (_isOwner)
				_cameraTarget = value ? FirstPersonCameraTarget : ThirdPersonCameraTarget;
				
			var rot = _cameraTarget.rotation.eulerAngles;
			_cameraTarget.rotation = Quaternion.Euler(rot.x, _cinemachineTargetYaw, rot.z);

			if (_isOwner)
			{
				CinemachineVirtualCameraInstance.Instance.FirstPerson = value;
				CinemachineVirtualCameraInstance.Instance.Follow(_cameraTarget);
			}
		}

        private void CameraRotation(bool lockInput = false)
        {
            //  Auto-find look joystick if missing
            if (lookJoystick == null)
            {
                lookJoystick = GameObject.Find("Variable Joystick Look")?.GetComponent<Joystick>();
            }

            bool allowInput = _isOwner && !lockInput;
            if (!allowInput) return;

            // Combine mouse input + joystick input
            float inputX = Input.GetAxisRaw("Mouse X");
            float inputY = Input.GetAxisRaw("Mouse Y");

            if (lookJoystick != null)
            {
                inputX += lookJoystick.Horizontal * 5f;  // Sensitivity
                inputY += lookJoystick.Vertical * 5f;
            }

            _cinemachineTargetYaw += inputX;
            _cinemachineTargetPitch = ClampAngle(_cinemachineTargetPitch - inputY, BottomClamp, TopClamp);

            // Apply to player rotation in first person
            if (_firstPerson)
            {
                transform.rotation = Quaternion.Euler(0f, _cinemachineTargetYaw, 0f);
            }

            // Apply to camera target rotation
            Quaternion targetRotation = Quaternion.Euler(_cinemachineTargetPitch + CameraAngleOverride, _cinemachineTargetYaw, 0.0f);

            if (!_firstPerson)
            {
                _cameraTarget.rotation = targetRotation;
            }
            else
            {
                _cameraTarget.rotation = Quaternion.Lerp(
                    _cameraTarget.rotation,
                    targetRotation,
                    Time.deltaTime * (FirstPersonCameraRotationSmoothing / Time.smoothDeltaTime));
            }

            // Update animator head look if needed
            if (_hasAnimator)
            {
                Vector3 eulerDifference = new Vector3(_cinemachineTargetPitch, _cinemachineTargetYaw, 0f) - transform.localRotation.eulerAngles;
                eulerDifference = NormalizeEulerAnglesXY(eulerDifference);

                _animator.SetFloat(_animIDHeadLookY, Mathf.Clamp(eulerDifference.y, -90f, 90f));
                _animator.SetFloat(_animIDHeadLookX, Mathf.Clamp(eulerDifference.x, -90f, 90f));
            }

            Commit();
        }
    }
}