// Static candidate scan for native writes that may set map event flag bit zero.
// @category CastleOfTheWinds
import ghidra.app.script.GhidraScript;
import ghidra.program.model.listing.Instruction;
import ghidra.program.model.listing.InstructionIterator;
import ghidra.program.model.scalar.Scalar;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.Locale;
import java.util.Set;

public class FindMapFlagPointerWrites extends GhidraScript {
    private static final Set<String> WRITES = Set.of(
        "MOV", "OR", "AND", "XOR", "ADD", "SUB", "INC", "DEC", "NOT", "NEG",
        "SHL", "SHR", "SAR", "ROL", "ROR", "RCL", "RCR", "XCHG"
    );

    @Override
    public void run() throws Exception {
        if (getScriptArgs().length != 1) throw new IllegalArgumentException("Output path required");
        Path output = Path.of(getScriptArgs()[0]);
        StringBuilder result = new StringBuilder();
        result.append("# SHA256\t").append(currentProgram.getExecutableSHA256()).append('\n');
        result.append("# Scope\texplicit + 1 memory destinations; bit-0 ORs; byte MOV memory destinations").append('\n');
        InstructionIterator instructions = currentProgram.getListing().getInstructions(true);
        while (instructions.hasNext()) {
            Instruction instruction = instructions.next();
            String mnemonic = instruction.getMnemonicString().toUpperCase(Locale.ROOT);
            if (!WRITES.contains(mnemonic)) continue;
            String reason = "";
            int destinations = mnemonic.equals("XCHG") ? instruction.getNumOperands() :
                Math.min(1, instruction.getNumOperands());
            for (int operand = 0; operand < destinations; operand++)
                if (instruction.getDefaultOperandRepresentation(operand).contains("+ 0x1]"))
                    reason = "destination +1";
            if (mnemonic.equals("MOV") && instruction.getDefaultOperandRepresentation(0).startsWith("byte ptr ["))
                reason = "MOV byte memory destination";
            if (mnemonic.equals("OR") && instruction.getNumOperands() > 1 &&
                instruction.getDefaultOperandRepresentation(0).contains("[")) {
                Scalar value = instruction.getScalar(1);
                if (value != null && (value.getValue() & 1) != 0) reason = "OR immediate sets bit0";
            }
            if (reason.isEmpty()) continue;
            result.append(instruction.getAddress()).append('\t')
                .append(getFunctionContaining(instruction.getAddress())).append('\t').append(reason).append('\t')
                .append(instruction).append('\n');
        }
        Files.createDirectories(output.getParent());
        Files.writeString(output, result, StandardCharsets.UTF_8);
        println("Wrote map event-flag write candidates to " + output);
    }
}
