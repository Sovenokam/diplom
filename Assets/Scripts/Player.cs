using UnityEngine;
using System.Collections;
using Sirenix.OdinInspector;

public class Player : MonoBehaviour
{
    private GameObject _player;
    private Rigidbody _rigidbody;
    private bool isMoving = false;
    public int money = 0;
    public int maxMoney = 3;
    public Vector3 startPos;
    public OrangeBlock OrangeScript;
    public GreenBlock GreenScript;
    public bool LevelPlit = false;
    public bool LevelPlitAndMoney = false;

    private AddMoney addMoneyCS;

    /// <summary>
    /// Проверяет, выполняется ли сейчас движение
    /// </summary>
    public bool IsMoving => isMoving;

    [Header("Настройки анимации")]
    [SerializeField] private float animationDuration = 0.5f;
    [Header("Настройки проверки поверхности")]
    [SerializeField] private float checkDistance = 1.5f;

    private void Awake()
    {
        _player = this.gameObject;
        _rigidbody = GetComponent<Rigidbody>();
    }

    public void addMoney()
    {
        money++;
    }

    public bool getFinished()
    {
        if (!LevelPlit && !LevelPlitAndMoney)
            return this.money >= this.maxMoney;
        else if (LevelPlit)
            if (GreenScript != null)
                return GreenScript.Finished();
            else return false;
        else 
        {
            bool moneyBool = this.money >= this.maxMoney;
            bool greenBool = GreenScript != null ? GreenScript.Finished() : false;
            return moneyBool && greenBool;
        }
    }

    public bool GetOrange()
    {
        bool result = OrangeScript != null;
        return result;
    }

    private System.Collections.Generic.Queue<System.Action> _moveQueue = new System.Collections.Generic.Queue<System.Action>();
    private Coroutine _queueProcessor;

    [Button("Move Forward")]
    public void MoveForward(int repeat = 1)
    {
        for (int i = 0; i < repeat; i++)
            Forward();
    }

    private void Forward()
    {
        if (!isMoving)
            StartCoroutine(AnimateMove(Vector3.forward, 2));
        else
            QueueMove(() => MoveForward(2));
    }

    [Button("Move Backward")]
    public void MoveBackward(int repeat = 1)
    {
        for (int i = 0; i < repeat; i++)
            Backward();
    }

    private void Backward()
    {
        if (!isMoving)
            StartCoroutine(AnimateMove(Vector3.back, 2));
        else
            QueueMove(() => MoveBackward(2));
    }

    [Button("Move Left")]
    public void MoveLeft(int repeat = 1)
    {
        for (int i = 0; i < repeat; i++)
            Left();
    }

    private void Left()
    {
        if (!isMoving)
            StartCoroutine(AnimateMove(Vector3.left, 2));
        else
            QueueMove(() => MoveLeft(2));
    }

    [Button("Move Right")]
    public void MoveRight(int repeat = 1)
    {
        for (int i = 0; i < repeat; i++)
            Right();
    }

    private void Right()
    {
        if (!isMoving)
            StartCoroutine(AnimateMove(Vector3.right, 2));
        else
            QueueMove(() => MoveRight(2));
    }

    /// <summary>
    /// Добавляет команду движения в очередь
    /// </summary>
    private void QueueMove(System.Action moveAction)
    {
        _moveQueue.Enqueue(moveAction);

        if (_queueProcessor == null)
        {
            _queueProcessor = StartCoroutine(ProcessMoveQueue());
        }
    }

    /// <summary>
    /// Обрабатывает очередь команд движения
    /// </summary>
    private IEnumerator ProcessMoveQueue()
    {
        while (_moveQueue.Count > 0)
        {

            yield return new WaitWhile(() => isMoving);

            var moveAction = _moveQueue.Dequeue();
            moveAction?.Invoke();

            yield return new WaitForSeconds(0.1f);
        }
        
        _queueProcessor = null;
    }

    /// <summary>
    /// Очищает очередь команд (для сброса)
    /// </summary>
    public void ClearMoveQueue()
    {
        _moveQueue.Clear();
        if (_queueProcessor != null)
        {
            StopCoroutine(_queueProcessor);
            _queueProcessor = null;
        }
    }

    /// <summary>
    /// Проверяет, есть ли под игроком объект с тегом "map"
    /// </summary>
    private bool IsMapUnderPlayer()
    {

        RaycastHit hit;
        Vector3 rayStart = _player.transform.position;
        Vector3 rayDirection = Vector3.down;

        if (Physics.Raycast(rayStart, rayDirection, out hit, checkDistance))
        {

            if (hit.collider != null && hit.collider.CompareTag("map"))
            {
                return true;
            }
        }

        float offset = 0.3f;
        Vector3[] checkPoints = new Vector3[]
        {
            rayStart + new Vector3(offset, 0, offset),
            rayStart + new Vector3(-offset, 0, offset),
            rayStart + new Vector3(offset, 0, -offset),
            rayStart + new Vector3(-offset, 0, -offset)
        };
        
        foreach (Vector3 point in checkPoints)
        {
            if (Physics.Raycast(point, rayDirection, out hit, checkDistance))
            {
                if (hit.collider != null && hit.collider.CompareTag("map"))
                {
                    return true;
                }
            }
        }
        
        return false;
    }

    private IEnumerator AnimateMove(Vector3 direction, int repeat)
    {

        if (!IsMapUnderPlayer())
        {

            yield break;
        }

        _player.transform.rotation = Quaternion.Euler(0, 0, 0);
        isMoving = true;

        bool wasKinematic = _rigidbody != null ? _rigidbody.isKinematic : false;

        if (_rigidbody != null)
        {

            if (!wasKinematic)
            {
                _rigidbody.linearVelocity = Vector3.zero;
                _rigidbody.angularVelocity = Vector3.zero;
            }
            _rigidbody.isKinematic = true;
        }

        _player.transform.rotation = Quaternion.identity;

        Vector3 up = Vector3.up;
        Vector3 normalizedDirection = direction.normalized;
        bool isForwardBack = normalizedDirection == Vector3.forward || normalizedDirection == Vector3.back;

        for (int i = 0; i < repeat; i++)
        {
            Vector3 rotationAxis = Vector3.zero;

            if (normalizedDirection == Vector3.forward)
                rotationAxis = Vector3.right;
            else if (normalizedDirection == Vector3.back)
                rotationAxis = Vector3.left;
            else if (normalizedDirection == Vector3.left)
                rotationAxis = Vector3.forward;
            else if (normalizedDirection == Vector3.right)
                rotationAxis = Vector3.back;

            if (rotationAxis.magnitude < 0.001f)
            {

                rotationAxis = Vector3.Cross(normalizedDirection, Vector3.right).normalized;
                if (rotationAxis.magnitude < 0.001f)
                {
                    rotationAxis = Vector3.Cross(normalizedDirection, Vector3.forward).normalized;
                }
            }

            Vector3 startPosition = _player.transform.position;
            Vector3 targetPosition = startPosition + normalizedDirection;
            Quaternion startRotation = _player.transform.rotation;

            Quaternion targetRotation = Quaternion.AngleAxis(90f, rotationAxis) * startRotation;
            
            float elapsedTime = 0f;
            float stepDuration = animationDuration / repeat;

            while (elapsedTime < stepDuration)
            {
                float t = elapsedTime / stepDuration;

                _player.transform.position = Vector3.Lerp(startPosition, targetPosition, t);
                _player.transform.rotation = Quaternion.Lerp(startRotation, targetRotation, t);
                
                elapsedTime += Time.deltaTime;
                yield return null;
            }

            _player.transform.position = targetPosition;
            _player.transform.rotation = targetRotation;
        }

        if (isForwardBack)
        {
            Vector3 eulerAngles = _player.transform.eulerAngles;

            eulerAngles.x = Mathf.Round(eulerAngles.x / 90f) * 90f;
            eulerAngles.y = Mathf.Round(eulerAngles.y / 90f) * 90f;
            eulerAngles.z = Mathf.Round(eulerAngles.z / 90f) * 90f;
            _player.transform.rotation = Quaternion.Euler(eulerAngles);
        }

        if (_rigidbody != null)
        {
            _rigidbody.isKinematic = wasKinematic;

            if (!wasKinematic)
            {
                _rigidbody.linearVelocity = Vector3.zero;
                _rigidbody.angularVelocity = Vector3.zero;
            }
        }

        isMoving = false;
    }

    private void Update()
    {
        if (_player.transform.position.y <= -10)
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        AddMoney addMoneyCS = other.gameObject.GetComponent<AddMoney>();
        if (addMoneyCS != null)
        {
            this.addMoneyCS = addMoneyCS;
        }
    }

    public int GetFirst()
    {
        if (OrangeScript != null)
        {
            int value = OrangeScript.GetFirstParametr();
            return value;
        }
        else
        {
            return 0;
        }
    }

    public int GetLast()
    {
        if (OrangeScript != null)
        {
            int value = OrangeScript.GetLastParametr();
            return value;
        }
        else
        {
            return 0;
        }
    }

    public void SetPass(int Pas)
    {
        if (GreenScript != null)
            GreenScript.SetPassword(Pas);

    }

    public bool getIsPickUp()
    {
        bool result = false;
        if (addMoneyCS != null)
        {
            result = addMoneyCS.getIsPickUp();
        }
        return result;
    }

    public void PickUpMoney()
    {
        if (addMoneyCS != null)
        {
            addMoney();
            addMoneyCS.pickUp();
        }
    }
}