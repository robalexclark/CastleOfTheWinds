// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1038:104a; signature and types are provisional.
// Calls: []
// Callers: [FUN_1038_0c6c]

void __stdcall16far
FUN_1038_104a(undefined2 param_1,int param_2,int param_3,uint param_4,uint param_5)

{
  undefined2 *puVar1;
  int iVar2;
  undefined2 local_e;
  undefined2 local_a;
  
  if (param_5 < param_5 + param_3) {
    local_a = param_5 << 6;
    local_e = (param_5 + param_3) - param_5;
    do {
      if (param_4 < param_2 + param_4) {
        puVar1 = (undefined2 *)((local_a + param_4) * 3 + 0xcf2);
        iVar2 = (param_2 + param_4) - param_4;
        do {
          *puVar1 = CONCAT11((char)((uint)*puVar1 >> 8),1);
          *(byte *)((int)puVar1 + 1) = *(byte *)((int)puVar1 + 1) | 0x20;
          puVar1 = (undefined2 *)((int)puVar1 + 3);
          iVar2 = iVar2 + -1;
        } while (iVar2 != 0);
      }
      local_a = local_a + 0x40;
      local_e = local_e + -1;
    } while (local_e != 0);
  }
  return;
}


