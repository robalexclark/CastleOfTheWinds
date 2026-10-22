// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 10d0:0000; signature and types are provisional.
// Calls: [USER::MOVEWINDOW, FUN_10c8_0958, USER::GETCLIENTRECT, USER::SHOWWINDOW, USER::ISICONIC, USER::GETWINDOWRECT]
// Callers: [OBJLISTWNDPROC, WNDPROC, FUN_10d0_03ca, FUN_10c0_0f7a, INVENTORYWNDPROC]

void __cdecl16far FUN_10d0_0000(void)

{
  int *piVar1;
  undefined2 uVar2;
  int *piVar3;
  int iVar4;
  uint uVar5;
  int *piVar6;
  int unaff_BP;
  int iVar7;
  undefined2 unaff_CS;
  undefined2 uVar8;
  undefined2 unaff_SS;
  undefined2 uVar9;
  undefined2 uVar10;
  undefined2 uVar11;
  int local_5c [24];
  undefined1 local_2c [2];
  int local_2a;
  int local_26;
  undefined1 local_24 [2];
  int local_22;
  int local_1e;
  int local_1c;
  int local_1a;
  int local_18;
  int local_16;
  int local_14;
  int local_12;
  uint local_10;
  int local_e;
  undefined2 *local_c;
  int local_a;
  int *local_8;
  int *local_6;
  undefined2 uStack_4;
  int iStack_2;
  
                    /* Segment:    27
                       Offset:     000437f0
                       Length:     152e
                       Min Alloc:  152e
                       Flags:      1d10
                           Code
                           Discardable
                           Moveable
                           LoadOnCall
                           Impure (Non-shareable)
                        */
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  if ((DAT_10d8_4dc2 != 0) && (DAT_10d8_0786 != 0)) {
    uVar11 = DAT_10d8_4e8e;
    GETCLIENTRECT(unaff_CS,&local_1c,unaff_SS);
    iVar7 = local_16 - local_1a;
    uVar10 = DAT_10d8_4c66;
    GETWINDOWRECT(0x32f0,local_24,unaff_SS);
    uVar8 = 0x32f0;
    uVar9 = DAT_10d8_4c66;
    GETCLIENTRECT(0x32f0,local_2c,unaff_SS);
    local_12 = DAT_10d8_078a * 5 + local_1c;
    local_14 = -(local_12 - local_18);
    local_10 = local_14 / 0x50;
    local_c = (undefined2 *)(((local_1e - local_22) - local_26) + local_2a);
    if (iVar7 < ((int)local_c + 0x50) * DAT_10d8_4dc2) {
      local_e = local_16 / DAT_10d8_4dc2;
      iVar7 = 0;
      if (0 < DAT_10d8_4dc2) {
        local_6 = (int *)0x0;
        local_c = (undefined2 *)&DAT_10d8_4c66;
        do {
          uVar2 = *local_c;
          iVar4 = ISICONIC(uVar8,uVar2,uVar9,uVar10,uVar11);
          if (iVar4 != 0) {
            SHOWWINDOW(0x32f0,1);
          }
          MOVEWINDOW(0x32f0,1,local_e,local_14,local_6,local_12);
          uVar8 = 0x10c8;
          FUN_10c8_0958(uVar2);
          local_6 = (int *)((int)local_6 + local_e);
          local_c = (undefined2 *)((int)local_c + 0x11);
          iVar7 = iVar7 + 1;
        } while (iVar7 < DAT_10d8_4dc2);
      }
    }
    else {
      local_e = iVar7;
      local_a = 0;
      piVar6 = local_5c;
      if (0 < DAT_10d8_4dc2) {
        local_8 = (int *)&DAT_10d8_4c75;
        do {
          piVar3 = (int *)*local_8;
          if ((piVar3 == (int *)0x0) || (*(int *)(*piVar3 + 0x24) == 0)) {
            *piVar6 = (int)local_c + 0x50;
            piVar6[1] = (int)local_c;
            piVar6[2] = 0;
          }
          else {
            *piVar6 = (int)(((ulong)((*(int *)(*piVar3 + 0x24) + local_10) - 1) / (ulong)local_10) *
                           0x50) + (int)local_c;
            piVar6[1] = (int)local_c;
            piVar6[2] = (*(byte *)(*piVar3 + 9) & 0x40) >> 6;
          }
          local_8 = (int *)((int)local_8 + 0x11);
          piVar6 = piVar6 + 3;
          local_a = local_a + 1;
        } while (local_a < DAT_10d8_4dc2);
      }
      local_a = 0;
      local_6 = local_5c;
      iVar7 = local_e - (int)local_c * DAT_10d8_4dc2;
      uVar5 = local_10;
      if (iVar7 != 0) {
        iVar4 = 0;
        do {
          if (local_6[1] < *local_6) {
            if (iVar7 < 0x50) {
              local_6[1] = local_6[1] + iVar7;
              iVar7 = 0;
            }
            else {
              local_6[1] = local_6[1] + 0x50;
              iVar7 = iVar7 + -0x50;
            }
            uVar5 = 1;
          }
          iVar4 = iVar4 + 1;
          if (DAT_10d8_4dc2 == iVar4) {
            if (uVar5 == 0) break;
            uVar5 = 0;
            iVar4 = 0;
          }
          local_6 = local_5c + iVar4 * 3;
        } while (iVar7 != 0);
      }
      iVar4 = 0;
      local_6 = local_5c;
      while (iVar7 != 0) {
        if (local_6[2] == 0) {
          if (iVar7 < 0x50) {
            local_6[1] = local_6[1] + iVar7;
            iVar7 = 0;
          }
          else {
            local_6[1] = local_6[1] + 0x50;
            iVar7 = iVar7 + -0x50;
          }
          uVar5 = 1;
        }
        iVar4 = iVar4 + 1;
        if (DAT_10d8_4dc2 == iVar4) {
          if (uVar5 == 0) break;
          uVar5 = 0;
          iVar4 = 0;
        }
        local_6 = local_5c + iVar4 * 3;
      }
      local_a = 0;
      local_6 = (int *)0x0;
      if (0 < DAT_10d8_4dc2) {
        piVar6 = local_5c + 1;
        local_c = (undefined2 *)&DAT_10d8_4c66;
        do {
          uVar10 = *local_c;
          iVar7 = ISICONIC(uVar8,uVar10,uVar9);
          if (iVar7 != 0) {
            SHOWWINDOW(0x32f0,1);
          }
          MOVEWINDOW(0x32f0,1,*piVar6,local_14,local_6,local_12);
          uVar8 = 0x10c8;
          FUN_10c8_0958(uVar10);
          piVar1 = piVar6;
          piVar6 = piVar6 + 3;
          local_6 = (int *)((int)local_6 + *piVar1);
          local_c = (undefined2 *)((int)local_c + 0x11);
          local_a = local_a + 1;
        } while (local_a < DAT_10d8_4dc2);
      }
    }
  }
  return;
}


