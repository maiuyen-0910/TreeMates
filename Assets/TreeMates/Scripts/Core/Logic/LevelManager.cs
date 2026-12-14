using System;
namespace TreeMates
{
    public sealed class LevelManager
    {
        public LevelRuntime Current { get; internal set; }
        internal LevelRuntime Create(LevelDefinition definition)
        {
            var validation=LevelValidator.Validate(definition);
            if(!validation.IsValid) throw new ArgumentException(string.Join("\n",validation.Errors),nameof(definition));
            return new LevelRuntime(definition);
        }
    }
}
