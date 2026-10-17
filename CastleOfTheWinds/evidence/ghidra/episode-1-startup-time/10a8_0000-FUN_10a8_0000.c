// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:0000; signature and types are provisional.
// Calls: [FUN_10a8_1e5c, FUN_1060_4d72, FUN_1048_0298, FUN_1048_00ca]
// Callers: [FUN_1008_3168, LEARNSPELLDLGPROC, FUN_1080_070a]

void __stdcall16far FUN_10a8_0000(int param_1)

{
  char cVar1;
  int iVar2;
  int iVar3;
  int unaff_BP;
  int *piVar4;
  int iVar5;
  undefined1 local_58 [80];
  undefined2 *local_8;
  undefined2 local_6;
  undefined2 uStack_4;
  int iStack_2;
  
                    /* Segment:    22
                       Offset:     000372b0
                       Length:     396e
                       Min Alloc:  396e
                       Flags:      1d10
                           Code
                           Discardable
                           Moveable
                           LoadOnCall
                           Impure (Non-shareable)
                        */
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  iVar5 = param_1;
  if (param_1 == -1) {
    iVar3 = 0x63a;
    iVar2 = 0;
    do {
      iVar5 = iVar2;
      if (*(char *)(iVar3 + 4) == -1) break;
      iVar3 = iVar3 + 0xc;
      iVar2 = iVar2 + 1;
      iVar5 = param_1;
    } while (iVar2 < 0x20);
    if (iVar5 == -1) {
      return;
    }
  }
  iVar2 = iVar5 * 0xc;
  local_8 = (undefined2 *)(iVar2 + 0x63a);
  if (*(char *)(iVar2 + 0x63e) == -1) {
    cVar1 = (char)((*(char *)(iVar2 + 0x63d) * 3) / 2) - (char)DAT_10f8_4d04 / '\x04';
    *(char *)(iVar2 + 0x63e) = cVar1;
    if (cVar1 < '\x01') {
      *(undefined1 *)(iVar2 + 0x63e) = 1;
    }
    iVar2 = 0;
    local_6 = 0x81c;
    piVar4 = (int *)&DAT_10f8_081c;
    do {
      if (*piVar4 == -1) {
        *(int *)(iVar2 * 2 + 0x81c) = iVar5;
        FUN_10a8_1e5c();
        break;
      }
      iVar2 = iVar2 + 1;
      piVar4 = piVar4 + 1;
    } while (piVar4 < (int *)&DAT_10f8_0830);
    FUN_1060_4d72(0,0,0,0,*local_8,0x2a,local_58);
    FUN_1048_00ca(1,local_58);
  }
  else {
    FUN_1048_0298(1,0x209);
  }
  return;
}


