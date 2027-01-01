using System;

namespace LogFly
{
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    public sealed class LogAreaAttribute : Attribute
    {
        public LogAreaAttribute(string name = null)
        {
            Name = name;
        }

        public string Name { get; }

        public LogLevel DefaultLevel { get; set; } = LogLevel.Info;
    }
}
