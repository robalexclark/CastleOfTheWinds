// @category CastleOfTheWinds
import ghidra.app.script.GhidraScript;
import ghidra.program.model.symbol.Reference;
public class FindCastleReferences extends GhidraScript {
    public void run() throws Exception {
        if (getScriptArgs().length == 0) throw new IllegalArgumentException("Address required");
        for (String arg : getScriptArgs()) {
            var address = toAddr(arg);
            if (address == null) throw new IllegalArgumentException(arg);
            println("REFERENCES " + address);
            var refs = currentProgram.getReferenceManager().getReferencesTo(address);
            while (refs.hasNext()) {
                Reference ref = refs.next();
                println(ref.getFromAddress() + " " + getFunctionContaining(ref.getFromAddress()) + " " + getInstructionAt(ref.getFromAddress()));
            }
        }
    }
}
