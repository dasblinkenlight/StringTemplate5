namespace StringTemplate5;

// The values passed to the templates a user hands over to a render: the rendered template,
// and templates passed among the values and written as values
public interface IRuntimeVariables {

    bool TryGetValue(string name, out object? value);

    // Adds a value under a name that has none yet, or throws ArgumentException; several values go in a collection,
    // and the properties of an item in a record, an anonymous type, or a dictionary for data known only at run time
    IRuntimeVariables Add(string name, object? value);

    IRuntimeVariables Remove(string name);

}
