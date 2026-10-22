// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1038:1d08; signature and types are provisional.
// Calls: []
// Callers: [FUN_1038_07d4, FUN_1008_337a]

void __cdecl16far FUN_1038_1d08(void)

{
  undefined1 *puVar1;
  undefined2 *puVar2;
  int iVar3;
  undefined1 *puVar4;
  undefined2 *puVar5;
  
  puVar4 = (undefined1 *)&DAT_10d8_0cf2;
  for (iVar3 = 0x3000; iVar3 != 0; iVar3 = iVar3 + -1) {
    puVar1 = puVar4;
    puVar4 = puVar4 + 1;
    *puVar1 = 0;
  }
  puVar5 = (undefined2 *)&DAT_10d8_4a68;
  for (iVar3 = 0x1fe; iVar3 != 0; iVar3 = iVar3 + -1) {
    puVar2 = puVar5;
    puVar5 = (undefined2 *)((int)puVar5 + 1);
    *(undefined1 *)puVar2 = 0;
  }
  return;
}


