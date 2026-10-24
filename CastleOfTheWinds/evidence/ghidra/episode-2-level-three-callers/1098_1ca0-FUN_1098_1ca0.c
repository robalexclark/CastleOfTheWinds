// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1098:1ca0; signature and types are provisional.
// Calls: [FUN_1010_01fa, FUN_1040_1faa, FUN_1040_1f56]
// Callers: [FUN_1098_1b82, FUN_1098_0ba6, FUN_1098_1a1c]

int * __stdcall16far FUN_1098_1ca0(undefined2 param_1)

{
  int iVar1;
  int *piVar2;
  uint uVar3;
  uint uVar4;
  int unaff_BP;
  byte local_5 [3];
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  local_5[1] = 0xd8;
  local_5[2] = 0x10;
  iVar1 = FUN_1010_01fa(local_5,1,1,param_1);
  if (iVar1 == 1) {
    piVar2 = (int *)FUN_1040_1f56(local_5[0] + 1,0x42);
    iVar1 = *piVar2;
    uVar4 = (uint)local_5[0];
    uVar3 = FUN_1010_01fa(iVar1,1,uVar4,param_1);
    if (uVar3 == uVar4) {
      *(undefined1 *)((uint)local_5[0] + iVar1) = 0;
      return piVar2;
    }
    FUN_1040_1faa(piVar2);
  }
  return (int *)0x0;
}


