// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1070:1a3c; signature and types are provisional.
// Calls: []
// Callers: [FUN_1038_09a4]

void __cdecl16far FUN_1070_1a3c(void)

{
  byte *pbVar1;
  int iVar2;
  
  pbVar1 = (byte *)&DAT_10d8_042a;
  iVar2 = 0xc;
  do {
    if (*(int *)(pbVar1 + 0xc) != 0) {
      *(undefined2 *)
       (*(int *)((undefined2 *)&DAT_10d8_4a66)
                [*(byte *)(((uint)pbVar1[1] + (uint)*pbVar1 * 0x40) * 3 + 0xcf4)] + 2) =
           *(undefined2 *)(pbVar1 + 0xc);
      (pbVar1 + 0xc)[0] = 0;
      (pbVar1 + 0xc)[1] = 0;
    }
    pbVar1 = pbVar1 + 0xe;
    iVar2 = iVar2 + -1;
  } while (iVar2 != 0);
  return;
}


