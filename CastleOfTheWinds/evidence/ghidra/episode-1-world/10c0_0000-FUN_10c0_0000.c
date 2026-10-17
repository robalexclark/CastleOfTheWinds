// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10c0:0000; signature and types are provisional.
// Calls: [FUN_1088_0000, FUN_1010_0c82]
// Callers: [FUN_1050_0694]

void __cdecl16far FUN_10c0_0000(void)

{
  undefined1 uVar1;
  int iVar2;
  int unaff_BP;
  char *pcVar3;
  char *pcVar4;
  undefined2 uVar5;
  undefined2 unaff_CS;
  int local_e;
  char *local_a;
  undefined2 *local_6;
  undefined2 uStack_4;
  int iStack_2;
  
                    /* Segment:    25
                       Offset:     0003e5c0
                       Length:     0835
                       Min Alloc:  085a
                       Flags:      1d10
                           Code
                           Discardable
                           Moveable
                           LoadOnCall
                           Impure (Non-shareable)
                        */
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  _local_a = (char *)CONCAT22(unaff_CS,(char *)((int)(undefined2 *)&DAT_10f8_00b0 + 1));
  pcVar3 = (char *)s_Not_enough_memory_to_create_inve_10f8_013c + 0x1e;
  pcVar4 = (char *)&DAT_10f8_0ce2;
  iVar2 = 0x700;
  do {
    *pcVar4 = *pcVar3;
    pcVar4[1] = '\x06';
    pcVar4 = pcVar4 + 3;
    pcVar3 = pcVar3 + 1;
    iVar2 = iVar2 + -1;
  } while (iVar2 != 0);
  local_e = 0;
  do {
    uVar5 = (undefined2)((ulong)_local_a >> 0x10);
    pcVar3 = (char *)_local_a;
    iVar2 = (*_local_a * 0x40 + (int)pcVar3[1]) * 3;
    FUN_1010_0c82(iVar2 + 0xce2,0x10f8,pcVar3 + 2,uVar5,3);
    uVar1 = FUN_1088_0000(&local_6);
    *(undefined1 *)(iVar2 + 0xce4) = uVar1;
    FUN_1010_0c82(*local_6,0x10f8,pcVar3 + 5,uVar5,8);
    local_e = local_e + 1;
    _local_a = (char *)CONCAT22(uVar5,pcVar3 + 0xd);
  } while (local_e < 0xd);
  return;
}


