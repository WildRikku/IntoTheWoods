using System;
using System.Collections;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;

namespace IntoTheWoods.Characters {
    public class Falcon : MonoBehaviour {
        //Sounds
        public AudioSource caw;
        public AudioSource alarmedCaw;
        public AudioSource mouseKill;

        #region Hashes and constants

        private static readonly int Started = Animator.StringToHash("started");
        private static readonly int Attacking = Animator.StringToHash("attacking");
        private static readonly int Captured = Animator.StringToHash("captured");
        private static readonly int Landed = Animator.StringToHash("landed");
        private static readonly int Rising = Animator.StringToHash("rising");
        private const float DefaultHeight = 1.495f;
        private const float WaitOnGroundTime = 1.5f;
        private const float ApproachDistance = 2f;
        /// <summary>
        /// Shift value to position Falcon when attacking mouse (instead of exactly on mouse position)
        /// determined by what looks good
        /// </summary>
        private static readonly Vector3 mouseShift = new(0.155f, 0.431f, 0);
        private static readonly Vector3 mouseShiftBackLane = new(0.793f, 0.07f, 0);

        #endregion

        #region State Machine

        [Serializable]
        public abstract class State {
            public Action Done { get; set; }
            public Animator animator;

            public virtual void Exit() {
            }
        }

        [Serializable]
        public abstract class PassiveState : State {
            public abstract PassiveState Enter();
            public abstract bool UpdateState();
        }

        /// <summary>
        /// Base for all states that make the falcon go somewhere. <see cref="UpdateState"/> will return if the target has been reached
        /// and pass necessary shift in position as a parameter.
        /// </summary>
        [Serializable]
        public abstract class MoveState : State {
            /// <summary>
            /// 
            /// </summary>
            /// <param name="falcon"></param>
            /// <returns>Returns this instance so it can be saved when creating and immediately calling <see cref="Enter"/>
            /// </returns>
            public virtual MoveState Enter(Falcon falcon) {
                return this;
            }

            public abstract bool UpdateState(Falcon falcon, out Vector3 deltaPos);
        }

        [Serializable]
        public abstract class MoveToTargetState : MoveState {
            protected Vector3 currentTarget;

            protected MoveToTargetState(Vector3 currentTarget) {
                this.currentTarget = currentTarget;
            }
        }

        [Serializable]
        public class IdleSittingState : PassiveState {
            public override PassiveState Enter() {
                return this;
            }

            public override bool UpdateState() {
                return false;
            }

            public override void Exit() {
                animator.SetBool(Started, true);
            }
        }

        [Serializable]
        public class PatrolState : MoveState {
            private Vector2 _flyingDirection = new(-1, 0);
            public float leftEnd;
            public float rightEnd;

            public override bool UpdateState(Falcon falcon, out Vector3 deltaPos) {
                // Change flying and facing direction (scale) according to bounds
                // This also fixes things when falcon is spawned out of bounds
                if (falcon.transform.position.x < leftEnd) {
                    _flyingDirection = new(1, 0);
                    Vector3 scale = falcon.transform.localScale;
                    scale.x = -1;
                    falcon.transform.localScale = scale;
                }
                else if (falcon.transform.position.x > rightEnd) {
                    _flyingDirection = new(-1, 0);
                    Vector3 scale = falcon.transform.localScale;
                    scale.x = 1;
                    falcon.transform.localScale = scale;
                }
                deltaPos = new(falcon.speed * Time.deltaTime * _flyingDirection.x, 0);
                return false; // hacky since this is the only state that does not have an end
            }
        }

        /// <summary>
        /// Fly towards mouse target until reaching <see cref="Falcon.ApproachDistance"/> on x axis. Tracks mouse if moving.
        /// </summary>
        /// <seealso cref="ObserveState"/>
        [Serializable]
        public class ApproachingState : MoveToTargetState {
            private Vector2 _flyingDirection;
            protected readonly Mouse _mouse;
            protected Vector3 _mouseShift;

            public ApproachingState(Mouse mouse) : base(mouse.transform.position + (mouse.backLane ? mouseShiftBackLane : mouseShift)) {
                _mouse = mouse;
                _mouseShift = mouse.backLane ? mouseShiftBackLane : mouseShift;
            }

            public override MoveState Enter(Falcon falcon) {
                _flyingDirection = new(-Math.Sign(falcon.transform.localScale.x), 0); // keep direction
                return this;
            }

            public override bool UpdateState(Falcon falcon, out Vector3 deltaPos) {
                currentTarget = _mouse.transform.position + _mouseShift;
                deltaPos = new(falcon.speed * Time.deltaTime * _flyingDirection.x, 0);
                return Math.Abs((currentTarget - falcon.transform.position).x) <= ApproachDistance;
            }
        }

        /// <summary>
        /// Move falcon to ground as if attacking a mouse on the ground.
        /// </summary>
        [Serializable]
        public class AttackLandingState : ApproachingState {
            public AttackLandingState(Mouse mouse) : base(mouse) {
            }

            public override MoveState Enter(Falcon falcon) {
                animator.SetBool(Attacking, true);
                return this;
            }

            public override bool UpdateState(Falcon falcon, out Vector3 deltaPos) {
                currentTarget = _mouse.transform.position + _mouseShift;
                deltaPos = (currentTarget - falcon.transform.position).normalized * (falcon.speed * Time.deltaTime);
                return Math.Abs((currentTarget - falcon.transform.position).magnitude) < 0.1f;
            }

            public override void Exit() {
                animator.SetBool(Attacking, false);
            }
        }

        [Serializable]
        public class OnFloorState : PassiveState {
            private float _waitedTime;

            public override PassiveState Enter() {
                animator.SetBool(Landed, true);
                _waitedTime = 0;
                return this;
            }

            public override bool UpdateState() {
                _waitedTime += Time.deltaTime;
                return _waitedTime > WaitOnGroundTime;
            }

            public override void Exit() {
                animator.SetBool(Landed, false);
            }
        }

        /// <summary>
        /// When the falcon is captured, nothing needs to happen anymore
        /// </summary>
        [Serializable]
        public class CapturedState : State {
        }

        /// <summary>
        /// When attempting to capture falcon with a net with too few stones, it will escape with the net
        /// </summary>
        [Serializable]
        public class FailedCaptureState : PassiveState {
            public override PassiveState Enter() {
                throw new NotImplementedException();
            }

            public override bool UpdateState() {
                throw new NotImplementedException();
            }
        }

        [Serializable]
        public class RisingState : MoveToTargetState {
            public RisingState(Falcon falcon) : base(
                new(falcon.transform.position.x + 5 * -Math.Sign(falcon.transform.localScale.x), DefaultHeight, 0)) {
                // TODO do not hardcode x distance (use approach distance?)
            }

            public override MoveState Enter(Falcon falcon) {
                animator.SetBool(Rising, true);
                return this;
            }

            public override bool UpdateState(Falcon falcon, out Vector3 deltaPos) {
                deltaPos = (currentTarget - falcon.transform.position).normalized * (falcon.speed * Time.deltaTime);
                return Math.Abs((currentTarget - falcon.transform.position).magnitude) < 0.1f;
            }

            public override void Exit() {
                animator.SetBool(Rising, false);
            }
        }

        /// <summary>
        /// Fake Falcon returning to base with a captured mouse.
        /// It will fly until it is out of sight, then continue for <see cref="Screen.ScreenWidth"/>/<see cref="Falcon.speed"/>.
        /// </summary>
        [Serializable]
        public class ReturnBaseState : MoveState {
            protected Vector2 _FlyingDirection;
            /// <summary>
            /// stores if Falcon has left the screen the kids are on
            /// </summary>
            protected bool _HasLeftScreen;
            protected float _TimeOutOfSight;

            protected float _TimeOutOfSightMax;

            public ReturnBaseState(Falcon falcon) {
                _TimeOutOfSightMax = Screen.ScreenWidth / falcon.speed;
            }

            public override MoveState Enter(Falcon falcon) {
                _FlyingDirection = new(-Math.Sign(falcon.transform.localScale.x), 0); // keep direction
                return this;
            }

            public override bool UpdateState(Falcon falcon, out Vector3 deltaPos) {
                deltaPos = new(falcon.speed * Time.deltaTime * _FlyingDirection.x, 0);
                // only check one end since we know in which direction we are flying.
                bool onScreen = _FlyingDirection.x > 0
                    ? GameState.Instance.GetScreen().PositionInScreen(new Vector3(falcon.transform.position.x - falcon.extentBack, falcon.transform.position.y, 0))
                    : GameState.Instance.GetScreen().PositionInScreen(new Vector3(falcon.transform.position.x + falcon.extentBack, falcon.transform.position.y, 0));

                if (!onScreen && !_HasLeftScreen) {
                    _HasLeftScreen = true;
                    _TimeOutOfSight = 0;
                }
                else if (!onScreen) {
                    _TimeOutOfSight += Time.deltaTime;
                }
                else {
                    _HasLeftScreen = false;
                }

                return _TimeOutOfSight > _TimeOutOfSightMax;
            }
        }

        /// <summary>
        /// State of safety for children while Falcon is busy eating the mouse or whatever
        /// </summary>
        [Serializable]
        public class DeactivatedState : PassiveState {
            private float _waitedTime;
            public float WaitTime { get; set; }

            public override PassiveState Enter() {
                return this;
            }

            public override bool UpdateState() {
                _waitedTime += Time.deltaTime;
                return _waitedTime > WaitTime;
            }
        }

        /// <summary>
        /// Fly towards target and follow target around / wait above target.
        /// Only moves until target reached, then waits until target has reached some distance, to avoid glitching around. 
        /// </summary>
        [Serializable]
        public class ObserveState : MoveToTargetState {
            private const float ShortTriggerDistance = 0.2f; // value determined manually by testing what avoids glitching best
            private const float LongTriggerDistance = 4f;

            private readonly GameObject _targetObject;
            private Vector2 _flyingDirection;
            private bool _close;
            private bool _wasCloseOnce;
            private float _waitedTime;
            private readonly float _waitTime;
            private float _crahWaitedTime;

            /// <summary>
            /// 
            /// </summary>
            /// <param name="target"></param>
            /// <param name="waitTime">Time to wait after reaching the target (as determined by <see cref="ShortTriggerDistance"/>)</param>
            public ObserveState(GameObject target, float waitTime) : base(target.transform.position) {
                _targetObject = target;
                _waitTime = waitTime;
            }

            public override MoveState Enter(Falcon falcon) {
                _flyingDirection = new(Math.Sign(currentTarget.x - falcon.transform.position.x), 0);
                if (!falcon.alarmedCaw.isPlaying) {
                    falcon.alarmedCaw.Play();
                }
                Debug.Log("KRAH KRAH");
                return this;
            }

            public override bool UpdateState(Falcon falcon, out Vector3 deltaPos) {
                // wait until Falcon is flying (set when starting from sitting position)
                if (!falcon.Flying) {
                    deltaPos = Vector3.zero;
                    return false;
                }

                float distance = _targetObject.transform.position.x - falcon.transform.position.x;

                if (Math.Abs(distance) <= ShortTriggerDistance) {
                    // if we are inside ShortTriggerDistance, stop
                    _close = true;
                    _wasCloseOnce = true; // _close will probably never be set to false again but who knows. Start timer
                }
                else if (Math.Abs(distance) > LongTriggerDistance) {
                    // if we are not even inside LongTriggerDistance, start moving
                    _close = false;
                }
                if (!_close) {
                    currentTarget = _targetObject.transform.position;
                }

                _flyingDirection = new(Math.Sign(distance), 0);
                deltaPos = _close ? Vector3.zero : new(falcon.speed * Time.deltaTime * _flyingDirection.x, 0);

                // TODO change facing direction
                _crahWaitedTime += Time.deltaTime;
                if (_crahWaitedTime > 1) {
                    _crahWaitedTime = 0;
                    Debug.Log("KRAH KRAH");
                    if (!falcon.alarmedCaw.isPlaying) {
                        falcon.alarmedCaw.Play();
                    }
                }

                if (_wasCloseOnce) {
                    _waitedTime += Time.deltaTime;
                    return _waitedTime > _waitTime;
                }

                return false;
            }
        }

        /// <summary>
        /// Fly off super fast until witch is reached.
        /// Needs to be fast enough to always reach witch before children leave (or fake it because bird is magical).
        /// Very similar to <see cref="ReturnBaseState"/> but with higher speed and always flying towards witch house.
        /// </summary>
        [Serializable]
        public class TellWitchState : ReturnBaseState {
            public TellWitchState(Falcon falcon) : base(falcon) {
                _TimeOutOfSightMax = 7; // CONFIG: the kids have to walk at least 2 screens of 7.11 m at 1.7 m/s, that takes 8.4 s
            }

            public override MoveState Enter(Falcon falcon) {
                _FlyingDirection = new(1, 0); // towards witch house
                Vector3 scale = falcon.transform.localScale;
                scale.x = -1; // make Falcon look the right way
                falcon.transform.localScale = scale;
                return this;
            }

            public override bool UpdateState(Falcon falcon, out Vector3 deltaPos) {
                // First get return value from base function
                bool timeUp = base.UpdateState(falcon, out deltaPos);
                // Then override out value to be able to override speed
                deltaPos = new(falcon.speed * 2 * Time.deltaTime * _FlyingDirection.x, 0);

                // Also fulfill condition when the witch hut was reached before the time was up. It's dangerous being close to the witch!
                return timeUp || falcon.transform.position.x > 100.5f; // CONFIG: Witch house position 100.5
            }

            public override void Exit() {
            }
        }

        #endregion

        #region Properties

        [Header("Patrouille")]
        public float leftEnd;
        public float rightEnd;
        public float speed = 3f;
        public int currentScreen;

        [field: SerializeField]
        public float SafeTimeAfterCapture { get; private set; }

        [field: SerializeField]
        public Vector3 RespawnPoint { get; private set; }

        [Header("Config")]
        public float extentBack;
        public float extendFront;
        [Tooltip("Child object that contains the colliders and sprites")]
        public GameObject subFalcon;

        [SerializeField] private Animator animator;
        [SerializeReference] public State currentState;
        private Mouse _currentMouse;
        /// <summary>
        /// tracking a walker that has been spotted and was not protected by shadows
        /// </summary>
        private bool _trackingWalker;

        [ShowInInspector]
        public bool Flying { get; private set; }

        [ShowInInspector]
        private bool CanDetectKids => !GameState.Instance.KidsAreSafe && currentState is IdleSittingState or PatrolState;

        #endregion

        public event Action NotifiedWitch;

        private void Start() {
            if (currentState is MoveState moveState) {
                moveState.Enter(this);
            }
            else if (currentState is PassiveState passiveState) {
                passiveState.Enter();
            }
        }

        private void OnEnable() {
            GetComponentInChildren<AnimatorSignal>().AnimationEnded += OnStartingAnimationEnded;
        }

        private void OnDisable() {
            GetComponentInChildren<AnimatorSignal>().AnimationEnded -= OnStartingAnimationEnded;
        }

        private void Update() {
            bool stateDone = false;
            if (currentState is MoveState moveState) {
                stateDone = moveState.UpdateState(this, out Vector3 deltaPos);
                transform.position += deltaPos;
                // currentScreen can be -1 if we left the game area;
                // e.g. if ReturnBaseState caused the Falcon to fly longer than there was space
                // that is not a problem, but we cannot get any screen in that case
                if (currentScreen != -1) {
                    switch (GameState.Instance.GetScreen(currentScreen).CheckPositionSimple(transform.position)) {
                        case Screen.ScreenEdgeResult.LeavingLeft:
                            currentScreen--;
                            break;
                        case Screen.ScreenEdgeResult.LeavingRight:
                            currentScreen++;
                            break;
                    }
                }
            }
            else if (currentState is PassiveState passiveState) {
                stateDone = passiveState.UpdateState();
            }

            if (stateDone) {
                currentState.Done?.Invoke();
            }
        }

        /// <summary>
        /// Reset falcon to <see cref="IdleSittingState"/> except if it was captured. 
        /// </summary>
        /// <returns>True if successful, false if captured.</returns>
        public bool ResetToIdle() {
            if (currentState is CapturedState) {
                return false;
            }

            currentState = new IdleSittingState() {
                animator = animator
            };
            _currentMouse = null;
            _trackingWalker = false;
            return true;
        }

        private void OnStartingAnimationEnded() {
            Flying = true;
        }

        /// <summary>
        /// Find things. Detect mouse and children (player) colliders and start chains of states. 
        /// </summary>
        /// <seealso cref="OnMouseApproached"/>
        private void OnTriggerEnter2D(Collider2D other) {
            if (other.CompareTag("Mouse")) {
                Mouse mouse = other.GetComponent<Mouse>();
                if (mouse == null) {
                    mouse = other.GetComponentInParent<Mouse>();
                }

                if (mouse != null && mouse.mouseActive && _currentMouse == null) {
                    Debug.Log("SPOTTED MOUSE " + mouse.gameObject.name + " in " + mouse.transform.parent.gameObject.name);
                    currentState?.Exit();
                    currentState = new ApproachingState(mouse) {
                        Done = OnMouseApproached
                    }.Enter(this);
                    _currentMouse = mouse;
                }
            }
            else if ((other.CompareTag("Haensel") || other.CompareTag("Gretel")) && CanDetectKids && !_trackingWalker) {
                // Get Walker of detected collider
                Walker walker = other.GetComponent<Walker>();
                if (walker == null) {
                    walker = other.transform.parent.parent.GetComponent<Walker>();
                }
                if (walker == null) {
                    Debug.LogError("no walker found on a detected character (trigger enter)");
                    return;
                }

                // check if character/walker is on the same screen. Does not make sense but improves playability
                if (!GameState.Instance.GetScreen(walker.currentScreen).PositionInScreen(new(transform.position.x - extentBack, transform.position.y, 0))) {
                    Debug.Log("ignored offscreen " + walker.gameObject.name);
                    return;
                }
                _trackingWalker = true;

                Debug.Log("Found " + walker.gameObject.name);

                StartTrackingWalker(walker);
            }
        }

        private void OnTriggerStay2D(Collider2D other) {
            if ((other.CompareTag("Haensel") || other.CompareTag("Gretel")) && CanDetectKids && !_trackingWalker) {
                // walker entered the collider outside screen, need to re-check screen now
                // Get Walker of detected collider
                Walker walker = other.GetComponent<Walker>();
                if (walker == null) {
                    walker = other.transform.parent.parent.GetComponent<Walker>();
                }
                if (walker == null) {
                    Debug.LogError("no walker found on a detected character (trigger stay)");
                    return;
                }

                // check if character/walker is now on the same screen. Does not make sense but improves playability
                if (!GameState.Instance.GetScreen(walker.currentScreen).PositionInScreen(new(transform.position.x - extentBack, transform.position.y, 0))) {
                    return;
                }

                Debug.Log(walker.gameObject.name + " is now in screen");
                _trackingWalker = true;
                StartTrackingWalker(walker);
            }
        }

        private void StartTrackingWalker(Walker walker) {
            currentState?.Exit();
            currentState = new ObserveState(walker.gameObject, 2) {
                Done = () => {
                    currentState.Exit();
                    currentState = new TellWitchState(this) {
                        Done = () => {
                            Debug.Log("NOW THE WITCH KNOWS");
                            currentState = null;
                            NotifiedWitch?.Invoke();
                        }
                    }.Enter(this);
                }
            }.Enter(this);
        }

        /// <summary>
        /// Initiate mouse chain
        /// </summary>
        private void OnMouseApproached() {
            currentState.Exit();
            currentState = new AttackLandingState(_currentMouse) {
                animator = animator,
                Done = () => {
                    currentState.Exit();
                    StartCoroutine(KillMouseAfterFrame());
                    currentState = new OnFloorState {
                        animator = animator,
                        Done = () => {
                            currentState.Exit();
                            currentState = new RisingState(this) {
                                animator = animator,
                                Done = () => {
                                    currentState = new ReturnBaseState(this) {
                                        animator = animator,
                                        Done = () => {
                                            print("I'm gone");
                                            subFalcon.SetActive(false);
                                            currentState = new DeactivatedState {
                                                WaitTime = SafeTimeAfterCapture - Screen.ScreenWidth / speed, // reduce by time Falcon continues to fly out of sight in ReturnBaseState
                                                Done = () => {
                                                    print("respawn falcon");
                                                    transform.position = RespawnPoint;
                                                    Vector3 scale = transform.localScale;
                                                    scale.x = 1;
                                                    transform.localScale = scale;
                                                    subFalcon.SetActive(true);
                                                    // run through starting animation off-screen. kinda dumb but simple
                                                    animator.SetBool(Started, true);
                                                    currentState = new PatrolState {
                                                        leftEnd = leftEnd,
                                                        rightEnd = rightEnd
                                                    };
                                                }
                                            }.Enter();
                                        }
                                    }.Enter(this);
                                }
                            }.Enter(this);
                        }
                    }.Enter();
                }
            }.Enter(this);
        }

        public bool TryCapture() {
            if (currentState is OnFloorState) {
                currentState = new CapturedState();
                animator.SetBool(Captured, true);
                return true;
            }

            return false;
        }

        private IEnumerator KillMouseAfterFrame() {
            if (!mouseKill.isPlaying) {
                mouseKill.Play();
            }
            yield return new WaitForSeconds(0);
            _currentMouse.Reset();
            _currentMouse = null;
        }
    }
}
