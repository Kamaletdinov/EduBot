namespace Plunt.Interpreter.Sensors
{
    /// <summary>
    /// Represents the type of instance that can be detected in front of the robot.
    /// </summary>
    public enum InstanceType
    {
        None,
        Coin,
        Object,
        Space
    }

    /// <summary>
    /// Interface for providing sensor data to the interpreter.
    /// Implement this interface to provide real-world sensor data.
    /// </summary>
    public interface ISensorProvider
    {
        /// <summary>
        /// Checks if there is a coin in front of the robot.
        /// </summary>
        bool IsCoinInFront();

        /// <summary>
        /// Checks if there is an object in front of the robot.
        /// </summary>
        bool IsObjectInFront();

        /// <summary>
        /// Checks if there is empty space in front of the robot.
        /// </summary>
        bool IsSpaceInFront();

        /// <summary>
        /// Gets the current instance type in front of the robot.
        /// </summary>
        InstanceType GetInstanceInFront();
    }

    /// <summary>
    /// Mock implementation of ISensorProvider for testing purposes.
    /// </summary>
    public class MockSensorProvider : ISensorProvider
    {
        private InstanceType _currentInstance = InstanceType.None;

        /// <summary>
        /// Gets or sets the current instance type in front of the robot.
        /// </summary>
        public InstanceType CurrentInstance
        {
            get => _currentInstance;
            set => _currentInstance = value;
        }

        /// <summary>
        /// Gets or sets whether there is a coin in front of the robot.
        /// When set, updates CurrentInstance to Coin or None accordingly.
        /// </summary>
        public bool HasCoin
        {
            get => _currentInstance == InstanceType.Coin;
            set => _currentInstance = value ? InstanceType.Coin : InstanceType.None;
        }

        /// <summary>
        /// Sets the current instance type in front of the robot.
        /// </summary>
        public void SetInstance(InstanceType instance)
        {
            _currentInstance = instance;
        }

        /// <inheritdoc/>
        public bool IsCoinInFront()
        {
            return _currentInstance == InstanceType.Coin;
        }

        /// <inheritdoc/>
        public bool IsObjectInFront()
        {
            return _currentInstance == InstanceType.Object;
        }

        /// <inheritdoc/>
        public bool IsSpaceInFront()
        {
            return _currentInstance == InstanceType.Space;
        }

        /// <inheritdoc/>
        public InstanceType GetInstanceInFront()
        {
            return _currentInstance;
        }
    }
}
