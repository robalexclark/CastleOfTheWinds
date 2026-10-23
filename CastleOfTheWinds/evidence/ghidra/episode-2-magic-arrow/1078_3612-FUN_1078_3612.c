// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:3612; signature and types are provisional.
// Calls: [FUN_1040_1266]
// Callers: [FUN_1078_1142]

undefined2 __stdcall16far FUN_1078_3612(int param_1)

{
  int iVar1;
  uint uVar2;
  int iVar3;
  
  iVar3 = param_1 + 0x22;
  iVar1 = FUN_1040_1266(*(undefined1 *)(param_1 + 0x17),*(undefined1 *)(param_1 + 0x16));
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


