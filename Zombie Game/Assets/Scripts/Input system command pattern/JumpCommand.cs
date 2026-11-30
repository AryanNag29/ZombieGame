namespace ZombieGame
{
    public class JumpCommand : ICommand
    {
        #region References

        private readonly CharacterMovementAndRotation _character;

        #endregion

        #region Constructor

        public JumpCommand(CharacterMovementAndRotation character)
        {
            _character = character;
        }

        #endregion

        #region Functions

        public void Execute()
        {
            _character.TriggerJump();
        }

        #endregion
    }
}
