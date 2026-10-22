// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1008:1328; signature and types are provisional.
// Calls: [GDI::GETOBJECT, USER::SHOWCURSOR, KERNEL::GLOBALUNLOCK, USER::SELECTPALETTE, USER::LOADBITMAP, KERNEL::FREERESOURCE, USER::REALIZEPALETTE, GDI::CREATEPALETTE, FUN_1040_1e90, GDI::BITBLT, FUN_1040_1faa, FUN_1090_1cb4, FUN_1088_0e74, FUN_1040_1f06, USER::BEGINPAINT, GDI::GETDEVICECAPS, KERNEL::LOADRESOURCE, USER::ENDPAINT, GDI::ANIMATEPALETTE, USER::GETCLIENTRECT, GDI::SELECTOBJECT, KERNEL::FINDRESOURCE, FUN_1040_1f56, GDI::DELETEOBJECT, KERNEL::LOCKRESOURCE, GDI::CREATEDIBITMAP]
// Callers: [STARTUPWNDPROC]

void __stdcall16far FUN_1008_1328(undefined2 param_1)

{
  int *piVar1;
  uint *puVar2;
  undefined4 uVar3;
  ulong uVar4;
  uint uVar5;
  undefined2 *puVar6;
  int iVar7;
  int unaff_BP;
  uint *puVar8;
  undefined2 uVar9;
  undefined2 unaff_SS;
  uint *puVar10;
  uint uVar11;
  undefined2 uVar12;
  undefined1 local_d6 [4];
  int local_d2;
  int local_d0;
  int local_ce;
  int local_cc;
  undefined2 *local_c0;
  int local_be;
  int local_bc [2];
  int local_b8;
  int local_b6;
  int local_b4;
  uint local_b2;
  int local_b0;
  int local_ae;
  int local_aa;
  int local_8a [32];
  int local_4a;
  uint local_48;
  int local_46;
  uint local_44;
  uint local_42;
  int local_40;
  int local_3e;
  int local_3c;
  undefined4 local_3a;
  int local_36;
  int *local_2c;
  int local_2a;
  int local_28;
  int local_26;
  undefined1 local_24 [32];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  SHOWCURSOR();
  local_28 = BEGINPAINT(0x32f0,local_24,unaff_SS,param_1);
  if (local_28 != 0) {
    if ((DAT_10d8_4fcf & 4) == 4) {
      uVar9 = 0x32f0;
      uVar12 = DAT_10d8_3d38;
      iVar7 = LOADBITMAP(0x32f0,10,0);
      if (iVar7 == 0) {
        local_26 = 0;
      }
      else {
        local_26 = iVar7;
        GETOBJECT(0x32f0,&local_3a,unaff_SS,0xe);
        GETCLIENTRECT(0x32f0,&local_42,unaff_SS);
        local_2c = (int *)(local_3c + -0x150 >> 1);
        local_2a = local_3e - local_3a._2_2_ >> 1;
        FUN_1088_0e74(local_26,local_2c,local_2a,local_28);
        DELETEOBJECT(0x1088,local_26,param_1,iVar7,uVar12);
        uVar9 = 0x32f0;
        uVar12 = DAT_10d8_3d38;
        iVar7 = LOADBITMAP(0x32f0,0xb,0);
        local_26 = iVar7;
        if (iVar7 != 0) {
          GETOBJECT(0x32f0,&local_3a,unaff_SS,0xe);
          local_2a = local_3e - local_3a._2_2_ >> 1;
          FUN_1088_0e74(local_26,local_2c + 0x73,local_2a,local_28);
          uVar9 = 0x32f0;
          DELETEOBJECT(0x1088,local_26,iVar7,uVar12);
        }
      }
    }
    else {
      uVar5 = GETDEVICECAPS(0x32f0,0x26);
      if (((uVar5 & 0x100) == 0) || (iVar7 = GETDEVICECAPS(0x32f0,0x68), iVar7 < 0x40)) {
        local_48 = FUN_1040_1e90(local_28);
        local_b0 = 0;
        local_b2 = 0;
        uVar12 = DAT_10d8_3d38;
        puVar6 = (undefined2 *)LOADBITMAP(0x1040,10,0);
        local_c0 = puVar6;
        if (puVar6 != (undefined2 *)0x0) {
          uVar9 = 0x32f0;
          uVar5 = 0x16e8;
          uVar11 = local_48;
          local_ce = SELECTOBJECT(0x32f0,puVar6);
          if (local_ce != 0) {
            puVar6 = local_c0;
            GETOBJECT(0x32f0,&local_3a,unaff_SS,0xe);
            GETCLIENTRECT(0x32f0,local_d6,unaff_SS);
            local_be = local_d2 - local_3a._2_2_ >> 1;
            local_b4 = (local_d0 - local_36) + -0x6a >> 1;
            local_40 = 0;
            for (local_42 = 0; (local_40 < 1 && ((local_40 < 0 || (local_42 < 0xb52))));
                local_42 = local_42 + 1) {
              local_bc[0] = (int)(CONCAT22(local_b0,local_b2) / 0x3f);
              local_4a = (int)(CONCAT22(local_b0,local_b2) % 0x3f);
              BITBLT(0x32f0,0x20,0xcc,local_bc[0] * 5,local_4a * 7,local_48,5,7,
                     local_bc[0] * 5 + local_b4,local_4a * 7 + local_be);
              uVar5 = local_b2 + 0x349;
              local_b0 = local_b0 + (uint)(0xfcb6 < local_b2);
              if ((local_b0 == 0) && (uVar5 < 0xb53)) {
                local_b0 = 0;
                local_b2 = uVar5;
              }
              else {
                local_b2 = local_b2 - 0x809;
                local_b0 = local_b0 - (uint)(uVar5 < 0xb52);
              }
              local_40 = local_40 + (uint)(0xfffe < local_42);
            }
            uVar5 = local_48;
            SELECTOBJECT(0x32f0,local_ce);
            uVar9 = param_1;
          }
          DELETEOBJECT(0x32f0,local_c0,uVar5,uVar9,puVar6,uVar11,uVar12);
          uVar12 = DAT_10d8_3d38;
          iVar7 = LOADBITMAP(0x32f0,0xb,0);
          local_26 = iVar7;
          if (iVar7 != 0) {
            GETOBJECT(0x32f0,&local_3a,unaff_SS,0xe);
            local_be = local_d2 - local_3a._2_2_ >> 1;
            FUN_1088_0e74(local_26,local_b4 + 0xe6,local_be,local_28);
            DELETEOBJECT(0x1088,local_26,iVar7,uVar12);
          }
        }
        uVar9 = 0x1040;
        FUN_1040_1f06(local_48);
      }
      else {
        GETCLIENTRECT(0x32f0,local_bc,unaff_SS);
        uVar9 = 0x1040;
        local_c0 = (undefined2 *)FUN_1040_1f56(0x48,0);
        if (local_c0 != (undefined2 *)0x0) {
          *local_c0 = 0x300;
          local_c0[1] = 0x10;
          local_46 = 0;
          do {
            uVar12 = DAT_1008_187a;
            local_c0[local_46 * 2 + 2] = DAT_1008_1878;
            local_c0[local_46 * 2 + 3] = uVar12;
            local_46 = local_46 + 1;
          } while (local_46 < 0x10);
          uVar12 = 0x10d8;
          local_2a = CREATEPALETTE(0x1008,local_c0);
          if (local_2a != 0) {
            iVar7 = local_28;
            local_42 = SELECTPALETTE(0x32f0,0,local_2a);
            if (local_42 != 0) {
              REALIZEPALETTE(0x32f0,local_28,iVar7,uVar12,param_1);
              uVar12 = DAT_10d8_3d38;
              local_be = FINDRESOURCE(0x32f0,2,0,10,0);
              if (local_be != 0) {
                uVar9 = DAT_10d8_3d38;
                local_b4 = LOADRESOURCE(0x32f0,local_be);
                if (local_b4 != 0) {
                  puVar10 = (uint *)LOCKRESOURCE(0x32f0,local_b4,uVar9,uVar12);
                  uVar4 = (ulong)puVar10 >> 0x10;
                  local_3a._0_2_ = (uint *)puVar10;
                  uVar3 = 0;
                  if (puVar10 != (uint *)0x0) {
                    puVar8 = &local_b2;
                    iVar7 = 0x14;
                    while( true ) {
                      local_3a._2_2_ = (int)((ulong)puVar10 >> 0x10);
                      if (iVar7 == 0) break;
                      iVar7 = iVar7 + -1;
                      puVar2 = puVar8;
                      puVar8 = puVar8 + 1;
                      *puVar2 = *(uint *)puVar10;
                      puVar10 = (uint *)CONCAT22(local_3a._2_2_,(uint *)puVar10 + 1);
                    }
                    local_3a._0_2_ = (uint *)((int)(uint *)local_3a + local_b2 + 0x40);
                    local_46 = 0;
                    local_2c = local_8a;
                    do {
                      piVar1 = local_2c + 1;
                      *local_2c = local_46;
                      local_46 = local_46 + 1;
                      local_2c = piVar1;
                    } while (local_46 < 0x10);
                    local_26 = CREATEDIBITMAP(0x32f0,1,&local_b2,unaff_SS,(uint *)local_3a,
                                              local_3a._2_2_,4,0,&local_b2,unaff_SS);
                    if (local_26 == 0) {
                      local_26 = 0;
                    }
                    else {
                      local_48 = (local_b6 - local_aa) - 0x6aU >> 1;
                      local_44 = (uint)(local_b8 - local_ae) >> 1;
                      FUN_1088_0e74(local_26,local_48,local_44,local_28);
                      local_4a = 0;
                      do {
                        local_46 = 0;
                        do {
                          iVar7 = local_46 * 4;
                          *(char *)(local_c0 + local_46 * 2 + 2) =
                               (char)((int)((uint)*(byte *)(iVar7 + 0x1878) * local_4a) / 0x31);
                          *(undefined1 *)((int)local_c0 + iVar7 + 5) =
                               (char)((int)((uint)*(byte *)(iVar7 + 0x1879) * local_4a) / 0x31);
                          *(char *)(local_c0 + local_46 * 2 + 3) =
                               (char)((int)((uint)*(byte *)(iVar7 + 0x187a) * local_4a) / 0x31);
                          local_46 = local_46 + 1;
                        } while (local_46 < 0x10);
                        iVar7 = local_2a;
                        ANIMATEPALETTE(0x1008,local_c0 + 2,0x10d8,0x10,0);
                        FUN_1090_1cb4(2);
                        local_4a = local_4a + 1;
                      } while (local_4a < 0x32);
                      DELETEOBJECT(0x1090,local_26,iVar7);
                      uVar12 = DAT_10d8_3d38;
                      iVar7 = LOADBITMAP(0x32f0,0xb,0);
                      local_26 = iVar7;
                      if (iVar7 != 0) {
                        GETOBJECT(0x32f0,&local_ce,unaff_SS,0xe);
                        local_44 = local_b8 - local_cc >> 1;
                        FUN_1088_0e74(local_26,local_48 + 0xe6,local_44,local_28);
                        DELETEOBJECT(0x1088,local_26,iVar7,uVar12);
                      }
                    }
                    GLOBALUNLOCK(0x32f0,local_b4);
                    uVar3 = CONCAT22(local_3a._2_2_,(uint *)local_3a);
                  }
                  local_3a = uVar3;
                  FREERESOURCE(0x32f0,local_b4);
                }
              }
              SELECTPALETTE(0x32f0,0,local_42);
            }
            DELETEOBJECT(0x32f0,local_2a);
          }
          uVar9 = 0x1040;
          FUN_1040_1faa(local_c0);
        }
      }
    }
    DAT_10d8_4fcf = DAT_10d8_4fcf | 4;
    ENDPAINT(uVar9,local_24,unaff_SS);
  }
  SHOWCURSOR(0x32f0,1);
  return;
}


