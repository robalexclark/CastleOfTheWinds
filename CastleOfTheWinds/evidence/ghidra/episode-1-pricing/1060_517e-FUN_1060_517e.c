// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1060:517e; signature and types are provisional.
// Calls: []
// Callers: [FUN_1060_4db6]

undefined2 __stdcall16far FUN_1060_517e(uint param_1)

{
  undefined2 uVar1;
  
  if (param_1 == 0x1e7) {
LAB_1060_51c7:
    uVar1 = 1;
  }
  else {
    if (param_1 < 0x1e8) {
      if ((0x164 < param_1) &&
         ((param_1 - 0x165 < 6 || param_1 == 0x16b ||
          ((0x74 < param_1 - 0x16b && (param_1 - 0x1e0 < 2 || param_1 == 0x1e2))))))
      goto LAB_1060_51c7;
    }
    else if ((0x228 < param_1) &&
            (((param_1 - 0x229 < 2 || param_1 == 0x22b || (param_1 == 0x255)) ||
             ((0x13a < param_1 - 0x255 && (param_1 - 0x390 < 2)))))) goto LAB_1060_51c7;
    uVar1 = 0;
  }
  return uVar1;
}


