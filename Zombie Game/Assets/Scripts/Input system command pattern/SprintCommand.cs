namespace ZombieGame
{
    public class SprintCommand : ICommand
    {
        #region References

        private readonly CharacterMovementAndRotation _character;
        private readonly bool _isSprinting;

        #endregion

        #region Constructor

        public SprintCommand(CharacterMovementAndRotation character, bool isSprinting)
        {
            _character = character;
            _isSprinting = isSprinting;
        }

        #endregion

        #region Functions

        public void Execute()
        {
            if (_isSprinting)
            {
                _character.ExecuteStartSprint();
            }
            else
            {
                _character.ExecuteStopSprint();
            }
        }

        #endregion
    }
}
