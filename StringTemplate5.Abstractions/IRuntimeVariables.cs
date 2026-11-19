namespace StringTemplate5;

// The values passed to the templates a user hands over to a render: the rendered template,
// and templates passed among the values and written as values
public interface IRuntimeVariables {

    bool TryGetValue(string name, out object? value);

    // Adds a value; a name added again holds a list of all the values added under it
    IRuntimeVariables Add(string name, object? value);

    IRuntimeVariables Remove(string name);

    // Adds an aggregate whose properties are listed in the spec, as in AddMany("user.{name,age}", "Ter", 42)
    IRuntimeVariables AddMany(string aggregateSpec, params object[] values);

}
