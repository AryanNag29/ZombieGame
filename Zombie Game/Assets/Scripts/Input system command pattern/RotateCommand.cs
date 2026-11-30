namespace ZombieGame
{
    public class RotateCommand : ICommand
    {
        #region References

        private readonly CharacterMovementAndRotation _character;

        #endregion

        #region Constructor

        public RotateCommand(CharacterMovementAndRotation character)
        {
            _character = character;
        }

        #endregion

        #region Functions

        public void Execute()
        {
            _character.ApplyRotation();
        }

        #endregion
    }
}
