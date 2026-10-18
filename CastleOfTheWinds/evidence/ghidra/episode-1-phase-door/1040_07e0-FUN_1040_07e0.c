// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1040:07e0; signature and types are provisional.
// Calls: [FUN_10a0_21ce, FUN_10a0_228a]
// Callers: [FUN_1058_062a, FUN_1058_0724, FUN_1058_0a4a, FUN_1040_0000]

undefined2 __stdcall16far FUN_1040_07e0(uint *param_1)

{
  int iVar1;
  undefined2 uVar2;
  uint uVar3;
  
  uVar3 = *param_1 & 0xff;
  iVar1 = FUN_10a0_21ce(uVar3);
  if ((((iVar1 == 0) || (uVar3 < 0x67)) || (0xf < uVar3 - 0x67)) || ((char)param_1[1] == '\0')) {
    uVar2 = FUN_10a0_228a(uVar3);
  }
  else {
    uVar2 = 1;
  }
  return uVar2;
}


