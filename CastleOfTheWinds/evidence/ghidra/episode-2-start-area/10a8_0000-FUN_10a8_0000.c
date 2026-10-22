// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 10a8:0000; signature and types are provisional.
// Calls: [FUN_1070_0000, FUN_1010_0c82]
// Callers: [FUN_1038_09d0]

void __cdecl16far FUN_10a8_0000(void)

{
  undefined1 uVar1;
  int iVar2;
  char *pcVar3;
  int unaff_BP;
  undefined1 *puVar4;
  undefined1 *puVar5;
  undefined2 uVar6;
  undefined2 unaff_CS;
  int local_e;
  char *local_a;
  undefined2 *local_6;
  undefined2 uStack_4;
  int iStack_2;
  
                    /* Segment:    22
                       Offset:     0003e5a0
                       Length:     0e4e
                       Min Alloc:  0e5e
                       Flags:      1d10
                           Code
                           Discardable
                           Moveable
                           LoadOnCall
                           Impure (Non-shareable)
                        */
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  _local_a = (char *)CONCAT22(unaff_CS,(char *)((int)(undefined2 *)&DAT_10d8_00b0 + 1));
  puVar4 = (undefined1 *)0x25e;
  puVar5 = (undefined1 *)&DAT_10d8_0cf2;
  iVar2 = 0xc00;
  do {
    *puVar5 = *puVar4;
    puVar5[1] = 6;
    puVar5 = puVar5 + 3;
    puVar4 = puVar4 + 1;
    iVar2 = iVar2 + -1;
  } while (iVar2 != 0);
  local_e = 0;
  do {
    uVar6 = (undefined2)((ulong)_local_a >> 0x10);
    pcVar3 = (char *)_local_a;
    iVar2 = (*_local_a * 0x40 + (int)pcVar3[1]) * 3;
    FUN_1010_0c82(iVar2 + 0xcf2,0x10d8,pcVar3 + 2,uVar6,3);
    uVar1 = FUN_1070_0000(&local_6);
    *(undefined1 *)(iVar2 + 0xcf4) = uVar1;
    FUN_1010_0c82(*local_6,0x10d8,pcVar3 + 5,uVar6,8);
    local_e = local_e + 1;
    _local_a = (char *)CONCAT22(uVar6,pcVar3 + 0xd);
  } while (local_e < 0x21);
  return;
}


