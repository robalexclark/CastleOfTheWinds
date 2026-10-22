// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1080:1df0; signature and types are provisional.
// Calls: []
// Callers: [FUN_1080_1880]

int __stdcall16far FUN_1080_1df0(uint param_1)

{
  int iVar1;
  int iVar2;
  uint *puVar3;
  
  if (param_1 == 0xffff) {
    iVar1 = -1;
  }
  else {
    iVar2 = 0x10;
    puVar3 = (uint *)0xf9a;
    iVar1 = 0x1080;
    do {
      if (*puVar3 <= param_1) {
        return iVar2;
      }
      puVar3 = puVar3 + -1;
      iVar2 = iVar2 + -1;
    } while (-1 < iVar2);
  }
  return iVar1;
}


