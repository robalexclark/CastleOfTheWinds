// Static analysis exporter; does not execute the original program.
// @category CastleOfTheWinds
import ghidra.app.script.GhidraScript;
import ghidra.app.decompiler.*;
import ghidra.program.model.listing.*;
import ghidra.program.model.mem.*;
import ghidra.program.model.symbol.*;
import java.io.*;
import java.nio.charset.StandardCharsets;
import java.nio.file.*;
import java.util.*;

public class RecoverCastle extends GhidraScript {
    public void run() throws Exception {
        String[] args = getScriptArgs();
        if (args.length < 1) throw new IllegalArgumentException("Output directory required");
        Path output = Path.of(args[0]);
        Files.createDirectories(output);
        try (PrintWriter writer = new PrintWriter(Files.newBufferedWriter(output.resolve("inventory.tsv"), StandardCharsets.UTF_8))) {
            writer.println("# SHA256\t" + currentProgram.getExecutableSHA256());
            writer.println("# Language\t" + currentProgram.getLanguageID());
            writer.println("# Compiler\t" + currentProgram.getCompilerSpec().getCompilerSpecID());
            for (MemoryBlock block : currentProgram.getMemory().getBlocks()) writer.println("BLOCK\t" + block.getName() + "\t" + block.getStart() + "\t" + block.getEnd() + "\t" + block.isExecute());
            FunctionIterator functions = currentProgram.getFunctionManager().getFunctions(true);
            while (functions.hasNext()) {
                Function function = functions.next();
                writer.println("FUNCTION\t" + function.getEntryPoint() + "\t" + function.getName() + "\t" + function.getBody().getNumAddresses() + "\t" + function.getSignature());
            }
            var symbols = currentProgram.getSymbolTable().getExternalSymbols();
            while (symbols.hasNext()) {
                Symbol symbol = symbols.next();
                writer.println("IMPORT\t" + symbol.getAddress() + "\t" + symbol.getName(true));
            }
        }
        LinkedHashSet<Function> selected = new LinkedHashSet<>();
        var functions = currentProgram.getFunctionManager().getFunctions(true);
        while (functions.hasNext()) {
            Function function = functions.next();
            boolean include = args.length == 1 && function.getName().equalsIgnoreCase("CREATECHARDLGPROC");
            for (int i = 1; i < args.length; i++) include |= function.getName().equalsIgnoreCase(args[i]) || function.getEntryPoint().toString().equalsIgnoreCase(args[i]);
            if (include) {
                selected.add(function);
                selected.addAll(function.getCalledFunctions(monitor));
            }
        }
        if (selected.isEmpty()) throw new IOException("No requested functions found.");
        DecompInterface decompiler = new DecompInterface();
        try {
            if (!decompiler.openProgram(currentProgram)) throw new IOException(decompiler.getLastMessage());
            for (Function function : selected) {
                MemoryBlock block = currentProgram.getMemory().getBlock(function.getEntryPoint());
                if (function.isExternal() || block == null || !block.isExecute()) continue;
                String stem = function.getEntryPoint().toString().replace(':', '_') + "-" + function.getName().replaceAll("[^a-zA-Z0-9_.-]", "_");
                DecompileResults result = decompiler.decompileFunction(function, 60, monitor);
                try (PrintWriter writer = new PrintWriter(Files.newBufferedWriter(output.resolve(stem + ".c"), StandardCharsets.UTF_8))) {
                    writer.println("// Ghidra-generated pseudocode, not original source. SHA256 " + currentProgram.getExecutableSHA256());
                    writer.println("// Entry " + function.getEntryPoint() + "; signature and types are provisional.");
                    writer.println("// Calls: " + function.getCalledFunctions(monitor));
                    writer.println("// Callers: " + function.getCallingFunctions(monitor));
                    writer.println(result.decompileCompleted() ? result.getDecompiledFunction().getC() : "// FAILED " + result.getErrorMessage());
                }
                try (PrintWriter writer = new PrintWriter(Files.newBufferedWriter(output.resolve(stem + ".asm"), StandardCharsets.UTF_8))) {
                    InstructionIterator instructions = currentProgram.getListing().getInstructions(function.getBody(), true);
                    while (instructions.hasNext()) {
                        Instruction instruction = instructions.next();
                        writer.println(instruction.getAddress() + "\t" + HexFormat.of().formatHex(instruction.getBytes()) + "\t" + instruction);
                    }
                }
                println("Exported " + function.getEntryPoint() + " " + function.getName() + " success=" + result.decompileCompleted());
            }
        } finally { decompiler.dispose(); }
    }
}
