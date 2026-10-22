// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1070:1a96; signature and types are provisional.
// Calls: []
// Callers: [FUN_1038_0a22]

void __cdecl16far FUN_1070_1a96(void)

{
  byte bVar1;
  byte *pbVar2;
  int local_6;
  
  pbVar2 = (byte *)&DAT_10d8_042a;
  local_6 = 0xc;
  do {
    bVar1 = *(byte *)(((uint)pbVar2[1] + (uint)*pbVar2 * 0x40) * 3 + 0xcf4);
    *(undefined2 *)(pbVar2 + 0xc) =
         *(undefined2 *)(*(int *)((undefined2 *)&DAT_10d8_4a66)[bVar1] + 2);
    *(undefined2 *)(*(int *)((undefined2 *)&DAT_10d8_4a66)[bVar1] + 2) = 0;
    pbVar2 = pbVar2 + 0xe;
    local_6 = local_6 + -1;
  } while (local_6 != 0);
  return;
}


