// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1058:2bd2; signature and types are provisional.
// Calls: []
// Callers: [FUN_1050_1538]

void __stdcall16far FUN_1058_2bd2(char *param_1)

{
  uint *puVar1;
  uint uVar2;
  uint uVar3;
  int iVar4;
  
  if ((*param_1 == '\x03') || (*param_1 == '\x04')) {
    if (*param_1 == '\x03') {
      uVar3 = *(uint *)((uint)(byte)param_1[1] * 0xe + 0x22ab);
      iVar4 = *(int *)((uint)(byte)param_1[1] * 0xe + 0x22ad);
    }
    else {
      uVar3 = *(uint *)((uint)(byte)param_1[1] * 0xe + 0x1f51);
      iVar4 = *(int *)((uint)(byte)param_1[1] * 0xe + 0x1f53);
    }
    puVar1 = (uint *)(param_1 + 2);
    uVar2 = *puVar1;
    *puVar1 = *puVar1 - uVar3;
    *(uint *)(param_1 + 4) = (*(int *)(param_1 + 4) - iVar4) - (uint)(uVar2 < uVar3);
  }
  return;
}


