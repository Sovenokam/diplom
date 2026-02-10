using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PythonGames
{
    /// <summary>
    /// Диспетчер для выполнения действий в главном потоке Unity из других потоков
    /// </summary>
    public class UnityMainThreadDispatcher : MonoBehaviour
    {
        private static UnityMainThreadDispatcher _instance;
        private static readonly Queue<Action> _executionQueue = new Queue<Action>();
        private static readonly object _lock = new object();

        public static UnityMainThreadDispatcher Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("UnityMainThreadDispatcher");
                    _instance = go.AddComponent<UnityMainThreadDispatcher>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        void Update()
        {
            lock (_lock)
            {
                while (_executionQueue.Count > 0)
                {
                    _executionQueue.Dequeue()?.Invoke();
                }
            }
        }

        /// <summary>
        /// Выполняет действие в главном потоке Unity
        /// </summary>
        public static void Enqueue(Action action)
        {
            if (action == null) return;
            
            lock (_lock)
            {
                _executionQueue.Enqueue(action);
            }
        }

        /// <summary>
        /// Выполняет действие в главном потоке и ждет результата (блокирующий вызов)
        /// </summary>
        public static T EnqueueAndWait<T>(Func<T> func)
        {
            if (func == null) return default(T);

            T result = default(T);
            bool done = false;
            Exception exception = null;

            Enqueue(() =>
            {
                try
                {
                    result = func();
                }
                catch (Exception e)
                {
                    exception = e;
                }
                finally
                {
                    done = true;
                }
            });

            while (!done)
            {
                System.Threading.Thread.Sleep(1);
            }

            if (exception != null)
                throw exception;

            return result;
        }

        /// <summary>
        /// Выполняет действие в главном потоке и ждет завершения (блокирующий вызов)
        /// </summary>
        public static void EnqueueAndWait(Action action)
        {
            if (action == null) return;

            bool done = false;
            Exception exception = null;

            Enqueue(() =>
            {
                try
                {
                    action();
                }
                catch (Exception e)
                {
                    exception = e;
                }
                finally
                {
                    done = true;
                }
            });

            while (!done)
            {
                System.Threading.Thread.Sleep(1);
            }

            if (exception != null)
                throw exception;
        }
    }
}

