// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:1452; signature and types are provisional.
// Calls: [FUN_1058_1268]
// Callers: [FUN_1090_0874]

undefined2 __stdcall16far FUN_1090_1452(int param_1)

{
  int iVar1;
  uint uVar2;
  int iVar3;
  
  iVar3 = param_1 + 0x22;
  iVar1 = FUN_1058_1268(*(undefined1 *)(param_1 + 0x17),*(undefined1 *)(param_1 + 0x16));
  if (((iVar1 != 0) || ((*(byte *)(param_1 + 10) & 0x80) != 0)) &&
     (uVar2 = 0, *(char *)(param_1 + 0x12) != '\0')) {
    do {
      if ((*(byte *)(iVar3 + 1) & 1) != 0) {
        return 1;
      }
      iVar3 = iVar3 + 4;
      uVar2 = uVar2 + 1;
    } while (uVar2 < *(byte *)(param_1 + 0x12));
  }
  return 0;
}


