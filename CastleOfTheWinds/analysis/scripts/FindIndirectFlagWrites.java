// Enumerate explicit writes through register-based pointers that can alias map-cell flags.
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
import java.util.regex.Pattern;

public class FindIndirectFlagWrites extends GhidraScript {
    private static final Set<String> WRITES = Set.of(
        "MOV", "OR", "AND", "XOR", "ADD", "ADC", "SUB", "SBB", "INC", "DEC", "NOT", "NEG",
        "SHL", "SHR", "SAR", "ROL", "ROR", "RCL", "RCR", "XCHG"
    );
    private static final Pattern REGISTER_MEMORY = Pattern.compile(
        "\\[(?:[A-Z]{2,3})(?: \\+ (?:[A-Z]{2,3}|0X[0-9A-F]+))*(?: - 0X[0-9A-F]+)?\\]",
        Pattern.CASE_INSENSITIVE);

    @Override
    public void run() throws Exception {
        if (getScriptArgs().length != 1) throw new IllegalArgumentException("Output path required");
        Path output = Path.of(getScriptArgs()[0]);
        StringBuilder result = new StringBuilder();
        result.append("# SHA256\t").append(currentProgram.getExecutableSHA256()).append('\n');
        result.append("# Scope\texplicit register-based memory writes; implicit string stores are excluded\n");
        InstructionIterator instructions = currentProgram.getListing().getInstructions(true);
        while (instructions.hasNext()) {
            Instruction instruction = instructions.next();
            String mnemonic = instruction.getMnemonicString().toUpperCase(Locale.ROOT);
            if (!WRITES.contains(mnemonic)) continue;
            int destinations = mnemonic.equals("XCHG") ? instruction.getNumOperands() :
                Math.min(1, instruction.getNumOperands());
            for (int operand = 0; operand < destinations; operand++) {
                String representation = instruction.getDefaultOperandRepresentation(operand).toUpperCase(Locale.ROOT);
                if (!REGISTER_MEMORY.matcher(representation).find()) continue;
                Scalar immediate = instruction.getNumOperands() > 1 ? instruction.getScalar(1) : null;
                String bit0 = immediate != null && (immediate.getValue() & 1) != 0 ? "\timm-bit0=1" : "";
                result.append(instruction.getAddress()).append('\t')
                    .append(getFunctionContaining(instruction.getAddress())).append('\t')
                    .append(instruction.getDefaultOperandRepresentation(operand)).append(bit0).append('\t')
                    .append(instruction).append('\n');
            }
        }
        Files.createDirectories(output.getParent());
        Files.writeString(output, result, StandardCharsets.UTF_8);
        println("Wrote indirect write candidates to " + output);
    }
}
