// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1090:0000; signature and types are provisional.
// Calls: [FUN_1030_00ca, FUN_1090_1e5c, FUN_1030_0298, FUN_1048_4fd4]
// Callers: [FUN_1008_3168, LEARNSPELLDLGPROC, FUN_1068_070a]

void __stdcall16far FUN_1090_0000(int param_1)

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
  
                    /* Segment:    19
                       Offset:     00037140
                       Length:     3922
                       Min Alloc:  3922
                       Flags:      1d10
                           Code
                           Discardable
                           Moveable
                           LoadOnCall
                           Impure (Non-shareable)
                        */
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  iVar5 = param_1;
  if (param_1 == -1) {
    iVar3 = 0x558;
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
  local_8 = (undefined2 *)(iVar2 + 0x558);
  if (*(char *)(iVar2 + 0x55c) == -1) {
    cVar1 = (char)((*(char *)(iVar2 + 0x55b) * 3) / 2) - (char)DAT_10d8_4e0a / '\x04';
    *(char *)(iVar2 + 0x55c) = cVar1;
    if (cVar1 < '\x01') {
      *(undefined1 *)(iVar2 + 0x55c) = 1;
    }
    iVar2 = 0;
    local_6 = 0x73a;
    piVar4 = (int *)&DAT_10d8_073a;
    do {
      if (*piVar4 == -1) {
        *(int *)(iVar2 * 2 + 0x73a) = iVar5;
        FUN_1090_1e5c();
        break;
      }
      iVar2 = iVar2 + 1;
      piVar4 = piVar4 + 1;
    } while (piVar4 < (int *)&DAT_10d8_074e);
    FUN_1048_4fd4(0,0,0,0,*local_8,0x2a,local_58);
    FUN_1030_00ca(1,local_58);
  }
  else {
    FUN_1030_0298(1,0x209);
  }
  return;
}


