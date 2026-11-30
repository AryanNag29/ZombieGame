namespace ZombieGame
{
    public class MoveCommand : ICommand
    {
        #region References

        private readonly CharacterMovementAndRotation _character;

        #endregion

        #region Constructor

        public MoveCommand(CharacterMovementAndRotation character)
        {
            _character = character;
        }

        #endregion

        #region Functions

        public void Execute()
        {
            _character.CalculateMovement();
            _character.CalculateSpeed();
            _character.ApplySprint();
        }

        #endregion
    }
}
