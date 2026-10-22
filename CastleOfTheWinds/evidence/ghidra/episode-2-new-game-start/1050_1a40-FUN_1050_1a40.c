// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1050:1a40; signature and types are provisional.
// Calls: []
// Callers: [FUN_1008_3168]

void __cdecl16far FUN_1050_1a40(void)

{
  undefined1 *puVar1;
  int iVar2;
  undefined1 *puVar3;
  
  DAT_10d8_41f2 = 0x7f;
  puVar3 = (undefined1 *)&DAT_10d8_3d8c;
  for (iVar2 = 4; iVar2 != 0; iVar2 = iVar2 + -1) {
    puVar1 = puVar3;
    puVar3 = puVar3 + 1;
    *puVar1 = 0xff;
  }
  puVar3 = (undefined1 *)&DAT_10d8_3d7c;
  for (iVar2 = 3; iVar2 != 0; iVar2 = iVar2 + -1) {
    puVar1 = puVar3;
    puVar3 = puVar3 + 1;
    *puVar1 = 0xff;
  }
  return;
}


